namespace Mirra_Portal_API.Model
{
    public class Affiliate : Entity
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string? Password { get; set; }
        public string ReferralCode { get; set; }
        public bool IsEmailActivated { get; set; }
        public string? EmailActivationCode { get; set; }
        public int? EmailActivationFailedAttempts { get; set; }
    }
}
