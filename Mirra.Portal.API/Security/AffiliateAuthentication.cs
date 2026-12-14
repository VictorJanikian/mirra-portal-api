namespace Mirra_Portal_API.Security
{
    // Afiliados usam uma audiência própria para que o token deles nunca seja aceito nas rotas de cliente (e vice-versa).
    public static class AffiliateAuthentication
    {
        public const string Scheme = "AffiliateBearer";
        public const string Policy = "AffiliateBearer";
        public const string Audience = "Mirra Affiliates";
    }
}
