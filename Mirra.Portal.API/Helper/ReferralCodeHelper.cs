using System.Security.Cryptography;

namespace Mirra_Portal_API.Helper
{
    public static class ReferralCodeHelper
    {
        public const int CodeLength = 6;

        // Sem caracteres ambíguos (0/O, 1/I/L) porque o código é digitado e ditado pelos afiliados.
        private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static string Generate()
        {
            return RandomNumberGenerator.GetString(Alphabet, CodeLength);
        }

        public static string? Normalize(string? referralCode)
        {
            var normalized = referralCode?.Trim().ToUpperInvariant();
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }
    }
}
