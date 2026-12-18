namespace Mirra_Portal_API.Model
{
    public class AffiliateSocialLoginResult
    {
        public Affiliate Affiliate { get; init; }
        public Token? Token { get; init; }
        public string? ExternalLoginTicket { get; init; }
        public bool RequiresEmailActivation => Token == null;
    }
}
