using Mirra_Portal_API.Enums;

namespace Mirra_Portal_API.Model
{
    public class ExternalIdentity
    {
        public EExternalLoginProvider Provider { get; set; }
        public string Subject { get; set; }
        public string? Email { get; set; }
        public bool IsEmailVerifiedByProvider { get; set; }
        public string? Name { get; set; }
    }
}
