using Microsoft.IdentityModel.Tokens;
using Mirra_Portal_API.Enums;
using Mirra_Portal_API.Security;
using Mirra_Portal_API.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Mirra_Portal_API.Services
{
    // Quando o login social não traz e-mail verificado, a conta social só é ligada ao afiliado depois que o código
    // de ativação for confirmado. Este ticket assinado leva o vínculo pendente até a tela de ativação da mesma sessão.
    public class ExternalLoginTicketService : IExternalLoginTicketService
    {
        private const string Issuer = "Mirra AI";
        private const string Audience = "Mirra Affiliate Pending External Login";
        private const string ProviderClaim = "provider";
        private const string ProviderUserIdClaim = "provider_user_id";
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

        private readonly SigningConfigurations _signingConfigurations;

        public ExternalLoginTicketService(SigningConfigurations signingConfigurations)
        {
            _signingConfigurations = signingConfigurations;
        }

        public string Issue(int affiliateId, EExternalLoginProvider provider, string providerUserId)
        {
            var now = DateTime.UtcNow;
            var handler = new JwtSecurityTokenHandler();
            var ticket = handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Issuer,
                Audience = Audience,
                SigningCredentials = _signingConfigurations.SigningCredentials,
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new(ClaimTypes.Sid, affiliateId.ToString()),
                    new(ProviderClaim, provider.ToString()),
                    new(ProviderUserIdClaim, providerUserId)
                }),
                NotBefore = now,
                IssuedAt = now,
                Expires = now + Lifetime
            });
            return handler.WriteToken(ticket);
        }

        public (EExternalLoginProvider provider, string providerUserId)? Read(string ticket, int affiliateId)
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = _signingConfigurations.Key,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            try
            {
                var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
                var principal = handler.ValidateToken(ticket, validationParameters, out _);

                var ticketAffiliateId = principal.FindFirst(ClaimTypes.Sid)?.Value;
                var providerUserId = principal.FindFirst(ProviderUserIdClaim)?.Value;
                var isKnownProvider = Enum.TryParse<EExternalLoginProvider>(principal.FindFirst(ProviderClaim)?.Value, out var provider);

                if (ticketAffiliateId != affiliateId.ToString() || !isKnownProvider || string.IsNullOrEmpty(providerUserId))
                    return null;

                return (provider, providerUserId);
            }
            catch (Exception e) when (e is SecurityTokenException or ArgumentException)
            {
                return null;
            }
        }
    }
}
