using Microsoft.IdentityModel.Tokens;
using Mirra_Portal_API.Model;
using Mirra_Portal_API.Security;
using Mirra_Portal_API.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Mirra_Portal_API.Services
{
    public class TokenService : ITokenService
    {
        private const string CustomerAudience = "Web Apps";

        SigningConfigurations _signingConfigurations;

        public TokenService(SigningConfigurations signingConfigurations)
        {
            _signingConfigurations = signingConfigurations;
        }

        public Token GenerateToken(Customer customer)
        {
            return generateToken(customer.Id, customer.Name, customer.Email, CustomerAudience);
        }

        public Token GenerateAffiliateToken(Affiliate affiliate)
        {
            return generateToken(affiliate.Id, affiliate.Name, affiliate.Email, AffiliateAuthentication.Audience);
        }

        private Token generateToken(int userId, string name, string email, string audience)
        {
            DateTime createdDate = DateTime.Now;

            var identity = new ClaimsIdentity(new Claim[]
                {
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new(JwtRegisteredClaimNames.Nickname, name),
                new(JwtRegisteredClaimNames.Email, email),
                new(ClaimTypes.Sid, userId.ToString()),
             });

            DateTime expireDate = createdDate + TimeSpan.FromSeconds(86400);

            var handler = new JwtSecurityTokenHandler();
            var securityToken = handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = "Mirra AI",
                Audience = audience,
                SigningCredentials = _signingConfigurations.SigningCredentials,
                Subject = identity,
                NotBefore = createdDate,
                Expires = expireDate,
                IssuedAt = createdDate
            });

            return new Token()
            {
                Value = handler.WriteToken(securityToken),
                DateCreated = createdDate,
                DateExpiration = expireDate
            };
        }
    }
}
