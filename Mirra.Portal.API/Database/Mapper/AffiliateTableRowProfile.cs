using AutoMapper;
using Mirra_Portal_API.Database.DBEntities;
using Mirra_Portal_API.Model;

namespace Mirra_Portal_API.Database.Mapper
{
    public class AffiliateTableRowProfile : Profile
    {
        public AffiliateTableRowProfile()
        {
            CreateMap<Affiliate, AffiliateTableRow>()
                .ForMember(row => row.CreatedAt, options => options.Ignore())
                .ForMember(row => row.UpdatedAt, options => options.Ignore());

            CreateMap<AffiliateTableRow, Affiliate>();
        }
    }
}
