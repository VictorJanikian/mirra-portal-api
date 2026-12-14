using Mirra_Portal_API.Model;
using Mirra_Portal_API.Model.Requests;

namespace Mirra_Portal_API.Services.Interfaces
{
    public interface IAffiliateService
    {
        Task<Affiliate> Register(Affiliate newAffiliate);
        Task<(Token token, Affiliate affiliate)> ActivateEmail(string email, string code, string? externalLoginTicket);
        Task<(Token token, Affiliate affiliate)> Login(string email, string password);
        Task<AffiliateSocialLoginResult> SocialLogin(AffiliateSocialLoginRequest request);
        Task<Affiliate> GetById(int affiliateId);
        Task<List<ReferredCustomer>> GetReferredCustomers(int affiliateId);
    }
}
