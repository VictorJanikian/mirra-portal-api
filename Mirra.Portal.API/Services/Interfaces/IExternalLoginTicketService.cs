using Mirra_Portal_API.Enums;

namespace Mirra_Portal_API.Services.Interfaces
{
    public interface IExternalLoginTicketService
    {
        string Issue(int affiliateId, EExternalLoginProvider provider, string providerUserId);
        (EExternalLoginProvider provider, string providerUserId)? Read(string ticket, int affiliateId);
    }
}
