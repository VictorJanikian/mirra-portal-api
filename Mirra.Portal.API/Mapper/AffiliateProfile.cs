using AutoMapper;
using Mirra_Portal_API.Model;
using Mirra_Portal_API.Model.Requests;
using Mirra_Portal_API.Model.Responses;

namespace Mirra_Portal_API.Mapper
{
    public class AffiliateProfile : Profile
    {
        public AffiliateProfile()
        {
            CreateMap<AffiliateRegisterRequest, Affiliate>();
            CreateMap<Affiliate, AffiliateResponse>();
            CreateMap<Affiliate, AffiliateLoginResponse>();
            CreateMap<ReferredCustomer, ReferredCustomerResponse>()
                .ForMember(response => response.MaskedEmail, options => options.MapFrom(customer => maskEmail(customer.Email)));
        }

        private static string maskEmail(string email)
        {
            var atIndex = email.IndexOf('@');
            if (atIndex <= 0) return "***";
            var visiblePrefix = email[..Math.Min(2, atIndex)];
            return $"{visiblePrefix}***{email[atIndex..]}";
        }
    }
}
