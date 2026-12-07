using Mirra_Portal_API.Enums;
using Mirra_Portal_API.Model;

namespace Mirra_Portal_API.Services.Interfaces
{
    public interface IExternalIdentityValidator
    {
        Task<ExternalIdentity> Validate(EExternalLoginProvider provider, string idToken, string expectedNonce);
    }
}
