using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;

namespace Mirra_Portal_API.Security
{
    public static class JwtAuthenticator
    {
        public static IServiceCollection AddJwtSecurity(this IServiceCollection services, TokenConfigurations tokenConfigurations, string key)
        {
            services.AddAuthentication(authOptions =>
            {
                authOptions.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                authOptions.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(bearerOptions =>
                configureValidation(bearerOptions.TokenValidationParameters, tokenConfigurations.Issuer, tokenConfigurations.Audience, key))
            .AddJwtBearer(AffiliateAuthentication.Scheme, bearerOptions =>
                configureValidation(bearerOptions.TokenValidationParameters, tokenConfigurations.Issuer, AffiliateAuthentication.Audience, key));

            services.AddAuthorization(auth =>
            {
                auth.AddPolicy("Bearer", new AuthorizationPolicyBuilder()
                    .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme‌​)
                    .RequireAuthenticatedUser().Build());

                auth.AddPolicy(AffiliateAuthentication.Policy, new AuthorizationPolicyBuilder()
                    .AddAuthenticationSchemes(AffiliateAuthentication.Scheme)
                    .RequireAuthenticatedUser().Build());
            });

            return services;
        }

        private static void configureValidation(TokenValidationParameters paramsValidation, string issuer, string audience, string key)
        {
            paramsValidation.IssuerSigningKey = getSigningKey(key);
            paramsValidation.ValidAudience = audience;
            paramsValidation.ValidIssuer = issuer;
            paramsValidation.ValidateIssuerSigningKey = true;
            paramsValidation.ValidateLifetime = true;
            paramsValidation.ValidateIssuer = true;
            paramsValidation.ClockSkew = TimeSpan.Zero;
        }

        private static SecurityKey getSigningKey(string key)
        {

            var keyBytes = Convert.FromBase64String(key);

            var rsaParameters = new RSAParameters
            {
                Modulus = keyBytes,
                Exponent = new byte[] { 1, 0, 1 }
            };

            return new RsaSecurityKey(rsaParameters);
        }
    }
}
