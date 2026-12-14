using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Mirra_Portal_API.Database.DBEntities;
using Mirra_Portal_API.Database.Repositories.Interfaces;
using Mirra_Portal_API.Enums;
using Mirra_Portal_API.Model;

namespace Mirra_Portal_API.Database.Repositories
{
    public class AffiliateRepository : DefaultRepository, IAffiliateRepository
    {
        public AffiliateRepository(DatabaseContext context, IMapper mapper) : base(context, mapper)
        {
        }

        public async Task<Affiliate> Create(Affiliate affiliate)
        {
            var row = _mapper.Map<AffiliateTableRow>(affiliate);
            row.CreatedAt = DateTime.Now;
            row.UpdatedAt = row.CreatedAt;

            _context.Affiliates.Add(row);
            await _context.SaveChangesAsync();
            affiliate.Id = row.Id;
            return affiliate;
        }

        public async Task<Affiliate> Update(Affiliate affiliate)
        {
            var row = await _context.Affiliates.FirstOrDefaultAsync(databaseAffiliate => databaseAffiliate.Id == affiliate.Id);
            if (row == null) return affiliate;

            _mapper.Map(affiliate, row);
            row.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return _mapper.Map(row, affiliate);
        }

        public async Task<Affiliate?> GetById(int affiliateId)
        {
            var row = await _context.Affiliates.AsNoTracking().FirstOrDefaultAsync(affiliate => affiliate.Id == affiliateId);
            return _mapper.Map<Affiliate?>(row);
        }

        public async Task<Affiliate?> GetByEmail(string email)
        {
            var row = await _context.Affiliates.AsNoTracking().FirstOrDefaultAsync(affiliate => affiliate.Email == email);
            return _mapper.Map<Affiliate?>(row);
        }

        public async Task<bool> ReferralCodeExists(string referralCode)
        {
            return await _context.Affiliates.AnyAsync(affiliate => affiliate.ReferralCode == referralCode);
        }

        public async Task<Affiliate?> GetByExternalLogin(EExternalLoginProvider provider, string providerUserId)
        {
            var providerName = provider.ToString();
            var row = await _context.AffiliateExternalLogins
                .AsNoTracking()
                .Where(login => login.Provider == providerName && login.ProviderUserId == providerUserId)
                .Join(_context.Affiliates, login => login.AffiliateId, affiliate => affiliate.Id, (_, affiliate) => affiliate)
                .FirstOrDefaultAsync();
            return _mapper.Map<Affiliate?>(row);
        }

        public async Task AddExternalLogin(int affiliateId, EExternalLoginProvider provider, string providerUserId)
        {
            var now = DateTime.Now;
            _context.AffiliateExternalLogins.Add(new AffiliateExternalLoginTableRow
            {
                AffiliateId = affiliateId,
                Provider = provider.ToString(),
                ProviderUserId = providerUserId,
                CreatedAt = now,
                UpdatedAt = now
            });
            await _context.SaveChangesAsync();
        }

        public async Task RemoveExternalLogins(int affiliateId)
        {
            await _context.AffiliateExternalLogins
                .Where(login => login.AffiliateId == affiliateId)
                .ExecuteDeleteAsync();
        }

        public async Task<List<ReferredCustomer>> GetReferredCustomers(string referralCode)
        {
            return await _context.Customers
                .AsNoTracking()
                .Where(customer => customer.ReferralCode == referralCode && customer.IsEmailActivated)
                .OrderByDescending(customer => customer.CreatedAt)
                .Select(customer => new ReferredCustomer
                {
                    Name = customer.Name,
                    Email = customer.Email,
                    SubscriptionPlanId = customer.SubscriptionPlanId,
                    SubscriptionPlanName = customer.SubscriptionPlan.Name,
                    SubscriptionStatusName = customer.SubscriptionStatus.Name,
                    SignedUpAt = customer.CreatedAt
                })
                .ToListAsync();
        }
    }
}
