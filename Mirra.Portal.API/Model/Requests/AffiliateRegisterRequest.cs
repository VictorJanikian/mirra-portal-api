using System.ComponentModel.DataAnnotations;

namespace Mirra_Portal_API.Model.Requests
{
    public class AffiliateRegisterRequest
    {
        [Required]
        [MinLength(1, ErrorMessage = "Name can't be empty.")]
        public string Name { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; }
    }
}
