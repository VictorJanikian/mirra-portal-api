namespace Mirra_Portal_API.Model
{
    public class ReferredCustomer
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public int SubscriptionPlanId { get; set; }
        public string SubscriptionPlanName { get; set; }
        public string SubscriptionStatusName { get; set; }
        public DateTime? SignedUpAt { get; set; }
    }
}
