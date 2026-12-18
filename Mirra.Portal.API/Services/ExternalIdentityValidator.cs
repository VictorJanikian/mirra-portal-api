using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Mirra_Portal_API.Enums;
using Mirra_Portal_API.Exceptions;
using Mirra_Portal_API.Model;
using Mirra_Portal_API.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Mirra_Portal_API.Services
{
    public class ExternalIdentityValidator : IExternalIdentityValidator
    {
        private static readonly ConfigurationManager<OpenIdConnectConfiguration> googleConfiguration =
            createConfigurationManager("https://accounts.google.com/.well-known/openid-configuration");

        private static readonly ConfigurationManager<OpenIdConnectConfiguration> microsoftConfiguration =
            createConfigurationManager("https://login.microsoftonline.com/common/v2.0/.well-known/openid-configuration");

        private const string MicrosoftPersonalAccountsTenantId = "9188040d-6c67-4c5b-b112-36a304b66dad";

        private static readonly string[] googleIssuers = { "https://accounts.google.com", "accounts.google.com" };

        private readonly SocialLoginSettings _settings;

        public ExternalIdentityValidator(IOptions<SocialLoginSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task<ExternalIdentity> Validate(EExternalLoginProvider provider, string idToken, string expectedNonce)
        {
            var principal = await validateToken(provider, idToken);

            if (principal.FindFirst("nonce")?.Value != expectedNonce)
                throw new UnauthorizedException("Invalid social login token.");

            var subject = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? throw new UnauthorizedException("Invalid social login token.");

            return new ExternalIdentity
            {
                Provider = provider,
                Subject = subject,
                Email = readEmail(provider, principal),
                IsEmailVerifiedByProvider = isEmailVerifiedByProvider(provider, principal),
                Name = principal.FindFirst("name")?.Value
            };
        }

        private async Task<ClaimsPrincipal> validateToken(EExternalLoginProvider provider, string idToken)
        {
            var clientId = provider == EExternalLoginProvider.Google ? _settings.GoogleClientId : _settings.MicrosoftClientId;
            if (string.IsNullOrWhiteSpace(clientId))
                throw new BadRequestException($"{provider} login is not enabled.");

            var configurationManager = provider == EExternalLoginProvider.Google ? googleConfiguration : microsoftConfiguration;
            var openIdConfiguration = await configurationManager.GetConfigurationAsync(CancellationToken.None);

            var validationParameters = new TokenValidationParameters
            {
                ValidAudience = clientId,
                IssuerSigningKeys = openIdConfiguration.SigningKeys,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ValidIssuers = provider == EExternalLoginProvider.Google ? googleIssuers : null,
                IssuerValidator = provider == EExternalLoginProvider.Microsoft ? validateMicrosoftIssuer : null
            };

            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            try
            {
                return handler.ValidateToken(idToken, validationParameters, out _);
            }
            catch (Exception e) when (e is SecurityTokenException or ArgumentException)
            {
                throw new UnauthorizedException("Invalid social login token.");
            }
        }

        // O endpoint "common" da Microsoft emite tokens com o emissor específico do tenant do usuário,
        // então o emissor é validado contra o próprio claim "tid" do token.
        private static string validateMicrosoftIssuer(string issuer, SecurityToken token, TokenValidationParameters parameters)
        {
            var tenantId = (token as JwtSecurityToken)?.Payload.TryGetValue("tid", out var tid) == true ? tid?.ToString() : null;
            var expectedIssuer = $"https://login.microsoftonline.com/{tenantId}/v2.0";

            if (string.IsNullOrEmpty(tenantId) || issuer != expectedIssuer)
                throw new SecurityTokenInvalidIssuerException("Invalid Microsoft token issuer.");

            return issuer;
        }

        private static string? readEmail(EExternalLoginProvider provider, ClaimsPrincipal principal)
        {
            var email = principal.FindFirst("email")?.Value;
            if (string.IsNullOrEmpty(email) && provider == EExternalLoginProvider.Microsoft)
                email = principal.FindFirst("preferred_username")?.Value;
            return email?.Trim().ToLowerInvariant();
        }

        private static bool isEmailVerifiedByProvider(EExternalLoginProvider provider, ClaimsPrincipal principal)
        {
            return provider == EExternalLoginProvider.Google
                ? isTrue(principal.FindFirst("email_verified")?.Value)
                : isMicrosoftEmailVerified(principal);
        }

        // Em contas corporativas o administrador do tenant pode preencher qualquer e-mail no usuário ("nOAuth").
        // Só confiamos na claim "email" (nunca no preferred_username) de contas pessoais, verificadas pela própria
        // Microsoft, ou quando a claim opcional xms_edov confirma que o domínio do e-mail pertence ao tenant.
        private static bool isMicrosoftEmailVerified(ClaimsPrincipal principal)
        {
            if (string.IsNullOrEmpty(principal.FindFirst("email")?.Value))
                return false;

            var isPersonalAccount = principal.FindFirst("tid")?.Value == MicrosoftPersonalAccountsTenantId;
            return isPersonalAccount || isTrue(principal.FindFirst("xms_edov")?.Value);
        }

        private static bool isTrue(string? claimValue)
        {
            return string.Equals(claimValue, "true", StringComparison.OrdinalIgnoreCase) || claimValue == "1";
        }

        private static ConfigurationManager<OpenIdConnectConfiguration> createConfigurationManager(string metadataAddress)
        {
            return new ConfigurationManager<OpenIdConnectConfiguration>(
                metadataAddress,
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever());
        }
    }
}
