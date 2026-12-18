using System.ComponentModel.DataAnnotations.Schema;

namespace Mirra_Portal_API.Database.DBEntities
{
    [Table("affiliate_external_logins")]
    public class AffiliateExternalLoginTableRow : EntityTableRow
    {
        public int AffiliateId { get; set; }
        public string Provider { get; set; }
        public string ProviderUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
