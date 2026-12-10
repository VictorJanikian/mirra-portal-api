using Mirra_Portal_API.Database.Repositories.Interfaces;
using Mirra_Portal_API.Exceptions;
using Mirra_Portal_API.Helper;
using Mirra_Portal_API.Model;
using Mirra_Portal_API.Model.Requests;
using Mirra_Portal_API.Services.Interfaces;
using System.Security.Cryptography;

namespace Mirra_Portal_API.Services
{
    public class AffiliateService : IAffiliateService
    {
        private const int MaximumActivationAttempts = 5;
        private const int MaximumReferralCodeGenerationAttempts = 10;

        private readonly IAffiliateRepository _affiliateRepository;
        private readonly IEmailService _emailService;
        private readonly ITokenService _tokenService;
        private readonly IExternalIdentityValidator _externalIdentityValidator;
        private readonly IExternalLoginTicketService _externalLoginTicketService;

        public AffiliateService(IAffiliateRepository affiliateRepository, IEmailService emailService,
                                ITokenService tokenService, IExternalIdentityValidator externalIdentityValidator,
                                IExternalLoginTicketService externalLoginTicketService)
        {
            _affiliateRepository = affiliateRepository;
            _emailService = emailService;
            _tokenService = tokenService;
            _externalIdentityValidator = externalIdentityValidator;
            _externalLoginTicketService = externalLoginTicketService;
        }

        public async Task<Affiliate> Register(Affiliate newAffiliate)
        {
            newAffiliate.Email = normalizeEmail(newAffiliate.Email);
            var existingAffiliate = await _affiliateRepository.GetByEmail(newAffiliate.Email);

            if (existingAffiliate != null && existingAffiliate.IsEmailActivated)
                throw new BadRequestException($"Affiliate with email {newAffiliate.Email} already exists.");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(newAffiliate.Password);
            Affiliate affiliate;
            if (existingAffiliate != null)
            {
                await discardUnprovenAccess(existingAffiliate);
                existingAffiliate.Name = newAffiliate.Name;
                existingAffiliate.Password = hashedPassword;
                affiliate = existingAffiliate;
            }
            else
            {
                newAffiliate.Password = hashedPassword;
                newAffiliate.ReferralCode = await generateUniqueReferralCode();
                affiliate = await _affiliateRepository.Create(newAffiliate);
            }

            return await sendActivationCode(affiliate);
        }

        public async Task<(Token token, Affiliate affiliate)> ActivateEmail(string email, string code, string? externalLoginTicket)
        {
            var affiliate = await _affiliateRepository.GetByEmail(normalizeEmail(email))
                ?? throw new NotFoundException($"Affiliate with email {email} not found.");

            if (affiliate.IsEmailActivated)
                throw new BadRequestException("Affiliate e-mail already activated.");

            if (affiliate.EmailActivationFailedAttempts >= MaximumActivationAttempts)
                throw new BadRequestException("Too many failed attempts to activate email. Please contact support.");

            if (code != affiliate.EmailActivationCode)
            {
                affiliate.EmailActivationFailedAttempts = (affiliate.EmailActivationFailedAttempts ?? 0) + 1;
                await _affiliateRepository.Update(affiliate);
                throw new BadRequestException("Invalid activation code. Please try again.");
            }

            affiliate.IsEmailActivated = true;
            affiliate.EmailActivationCode = null;
            affiliate = await _affiliateRepository.Update(affiliate);
            await linkPendingExternalLogin(affiliate, externalLoginTicket);
            return (_tokenService.GenerateAffiliateToken(affiliate), affiliate);
        }

        private async Task linkPendingExternalLogin(Affiliate activatedAffiliate, string? externalLoginTicket)
        {
            await _affiliateRepository.RemoveExternalLogins(activatedAffiliate.Id);
            if (string.IsNullOrEmpty(externalLoginTicket)) return;

            var pendingLogin = _externalLoginTicketService.Read(externalLoginTicket, activatedAffiliate.Id);
            if (pendingLogin != null)
                await _affiliateRepository.AddExternalLogin(activatedAffiliate.Id, pendingLogin.Value.provider, pendingLogin.Value.providerUserId);
        }

        public async Task<(Token token, Affiliate affiliate)> Login(string email, string password)
        {
            var affiliate = await _affiliateRepository.GetByEmail(normalizeEmail(email));

            if (affiliate?.Password == null || !BCrypt.Net.BCrypt.Verify(password, affiliate.Password))
                throw new UnauthorizedException("Invalid email or password.");

            if (!affiliate.IsEmailActivated)
                throw new UnauthorizedException("E-mail not activated.");

            return (_tokenService.GenerateAffiliateToken(affiliate), affiliate);
        }

        public async Task<AffiliateSocialLoginResult> SocialLogin(AffiliateSocialLoginRequest request)
        {
            var identity = await _externalIdentityValidator.Validate(request.Provider, request.IdToken, request.Nonce);

            var linkedAffiliate = await _affiliateRepository.GetByExternalLogin(identity.Provider, identity.Subject);
            if (linkedAffiliate != null && linkedAffiliate.IsEmailActivated)
                return signedIn(linkedAffiliate);

            if (string.IsNullOrEmpty(identity.Email))
                throw new BadRequestException($"Your {identity.Provider} account did not share an e-mail address.");

            var existingAffiliate = await _affiliateRepository.GetByEmail(identity.Email);

            if (identity.IsEmailVerifiedByProvider)
                return signedIn(await signInWithVerifiedEmail(identity, existingAffiliate));

            if (existingAffiliate == null || !existingAffiliate.IsEmailActivated)
                return await requireEmailActivation(identity, existingAffiliate);

            throw new BadRequestException("An affiliate account with this e-mail already exists. Please sign in with your e-mail and password.");
        }

        private async Task<Affiliate> signInWithVerifiedEmail(ExternalIdentity identity, Affiliate? existingAffiliate)
        {
            Affiliate affiliate;
            if (existingAffiliate == null)
            {
                affiliate = await createAffiliate(identity, isEmailActivated: true);
            }
            else
            {
                if (!existingAffiliate.IsEmailActivated)
                    await discardUnprovenAccess(existingAffiliate);

                existingAffiliate.IsEmailActivated = true;
                existingAffiliate.EmailActivationCode = null;
                affiliate = await _affiliateRepository.Update(existingAffiliate);
            }

            await _affiliateRepository.AddExternalLogin(affiliate.Id, identity.Provider, identity.Subject);
            return affiliate;
        }

        // Sem garantia do provedor de que o e-mail é do usuário, nada é vinculado agora: o vínculo só é criado
        // quando o código enviado ao e-mail for confirmado junto com o ticket desta sessão.
        private async Task<AffiliateSocialLoginResult> requireEmailActivation(ExternalIdentity identity, Affiliate? pendingAffiliate)
        {
            var affiliate = pendingAffiliate ?? await createAffiliate(identity, isEmailActivated: false);
            affiliate = await sendActivationCode(affiliate);
            return new AffiliateSocialLoginResult
            {
                Affiliate = affiliate,
                ExternalLoginTicket = _externalLoginTicketService.Issue(affiliate.Id, identity.Provider, identity.Subject)
            };
        }

        private async Task<Affiliate> createAffiliate(ExternalIdentity identity, bool isEmailActivated)
        {
            return await _affiliateRepository.Create(new Affiliate
            {
                Name = string.IsNullOrWhiteSpace(identity.Name) ? identity.Email! : identity.Name,
                Email = identity.Email!,
                ReferralCode = await generateUniqueReferralCode(),
                IsEmailActivated = isEmailActivated
            });
        }

        private AffiliateSocialLoginResult signedIn(Affiliate affiliate)
        {
            return new AffiliateSocialLoginResult { Affiliate = affiliate, Token = _tokenService.GenerateAffiliateToken(affiliate) };
        }

        // Uma conta nunca ativada pode ter sido criada por outra pessoa usando este e-mail (com senha ou com uma
        // conta social sem e-mail verificado). Quando o dono do e-mail aparece, esses acessos anteriores são descartados.
        private async Task discardUnprovenAccess(Affiliate unactivatedAffiliate)
        {
            unactivatedAffiliate.Password = null;
            await _affiliateRepository.RemoveExternalLogins(unactivatedAffiliate.Id);
        }

        private async Task<Affiliate> sendActivationCode(Affiliate affiliate)
        {
            var activationCode = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
            affiliate.EmailActivationCode = activationCode;
            affiliate.EmailActivationFailedAttempts = 0;
            affiliate = await _affiliateRepository.Update(affiliate);
            await _emailService.SendAffiliateActivationCode(affiliate.Email, activationCode);
            return affiliate;
        }

        public async Task<Affiliate> GetById(int affiliateId)
        {
            return await _affiliateRepository.GetById(affiliateId)
                ?? throw new NotFoundException($"Affiliate with id {affiliateId} not found.");
        }

        public async Task<List<ReferredCustomer>> GetReferredCustomers(int affiliateId)
        {
            var affiliate = await GetById(affiliateId);
            return await _affiliateRepository.GetReferredCustomers(affiliate.ReferralCode);
        }

        private async Task<string> generateUniqueReferralCode()
        {
            for (var attempt = 0; attempt < MaximumReferralCodeGenerationAttempts; attempt++)
            {
                var referralCode = ReferralCodeHelper.Generate();
                if (!await _affiliateRepository.ReferralCodeExists(referralCode))
                    return referralCode;
            }
            throw new InvalidOperationException("Could not generate a unique referral code.");
        }

        private static string normalizeEmail(string email)
        {
            return email.Trim().ToLowerInvariant();
        }
    }
}
