using System.ComponentModel.DataAnnotations.Schema;

namespace Mirra_Portal_API.Database.DBEntities
{
    [Table("affiliates")]
    public class AffiliateTableRow : EntityTableRow
    {
        public string Name { get; set; }
        public string Email { get; set; }
        public string? Password { get; set; }
        public string ReferralCode { get; set; }
        public bool IsEmailActivated { get; set; }
        public string? EmailActivationCode { get; set; }
        public int? EmailActivationFailedAttempts { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
