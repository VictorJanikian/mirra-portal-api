using Mirra_Portal_API.Enums;
using Mirra_Portal_API.Model;

namespace Mirra_Portal_API.Database.Repositories.Interfaces
{
    public interface IAffiliateRepository
    {
        Task<Affiliate> Create(Affiliate affiliate);
        Task<Affiliate> Update(Affiliate affiliate);
        Task<Affiliate?> GetById(int affiliateId);
        Task<Affiliate?> GetByEmail(string email);
        Task<bool> ReferralCodeExists(string referralCode);
        Task<Affiliate?> GetByExternalLogin(EExternalLoginProvider provider, string providerUserId);
        Task AddExternalLogin(int affiliateId, EExternalLoginProvider provider, string providerUserId);
        Task RemoveExternalLogins(int affiliateId);
        Task<List<ReferredCustomer>> GetReferredCustomers(string referralCode);
    }
}
