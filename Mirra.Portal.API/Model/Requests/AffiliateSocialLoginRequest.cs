using Mirra_Portal_API.Enums;
using System.ComponentModel.DataAnnotations;

namespace Mirra_Portal_API.Model.Requests
{
    public class AffiliateSocialLoginRequest
    {
        [Required]
        public EExternalLoginProvider Provider { get; set; }

        [Required]
        public string IdToken { get; set; }

        [Required]
        public string Nonce { get; set; }
    }
}
