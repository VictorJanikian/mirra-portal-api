namespace Mirra_Portal_API.Model.Responses
{
    public class ReferredCustomerResponse
    {
        public string Name { get; set; }
        public string MaskedEmail { get; set; }
        public int SubscriptionPlanId { get; set; }
        public string SubscriptionPlanName { get; set; }
        public string SubscriptionStatusName { get; set; }
        public DateTime? SignedUpAt { get; set; }
    }
}
