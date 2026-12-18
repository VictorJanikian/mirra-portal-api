namespace Mirra_Portal_API.Model.Requests
{
    public class AffiliateActivateRequest
    {
        public string Email { get; set; }
        public string Code { get; set; }
        public string? ExternalLoginTicket { get; set; }
    }
}
