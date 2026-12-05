using AutoMapper;
using Insurancesys.web.Models;
using InsuranceSys.Domain.Entities;

namespace Insurancesys.web.Utility
{
    public sealed class ViewModelDtoMapping : Profile
    {
        public ViewModelDtoMapping()
        {
            #region ViewModel to DTO                        
            CreateMap<UsersViewModel, UsersEntity>();
            CreateMap<LeadViewModel, LeadEntity>()
                .ForMember(dest => dest.AssignedTo, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.ConvertedCustomerID, opt => opt.Ignore());
            CreateMap<CompanyViewModel, CompanyEntity>();
            CreateMap<InsuranceTypeViewModel, InsuranceTypeEntity>();
            CreateMap<LeadStatusViewModel, LeadStatusEntity>();
            CreateMap<CountryViewModel, CountryEntity>();
            CreateMap<StateViewModel, StateEntity>();
            CreateMap<CustomerViewModel, CustomerEntity>()
                .ForMember(dest => dest.EncryptedCustomerId, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedTo, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore());
            CreateMap<PolicyBasicDetailsViewModel, PolicyDetailsEntity>()
                .ForMember(dest => dest.PolicyStartDate, opt => opt.MapFrom(src => src.PolicyStartDate))
                .ForMember(dest => dest.PolicyDueDate, opt => opt.MapFrom(src => src.PolicyDueDate));
            CreateMap<PolicyVehicleDetailsViewModel, PolicyVehicleDetailsEntity>();
            CreateMap<PolicyPaymentDetailsViewModel, PolicyPaymentDetailsEntity>();
            CreateMap<FirePolicyRiskDetailsViewModel, FirePolicyRiskDetailsEntity>();
            CreateMap<BurglaryPolicyRiskDetailsViewModel, BurglaryPolicyRiskDetailsEntity>();
            #endregion

            #region DTO to ViewModel
            CreateMap<UsersEntity, UsersViewModel>();
            CreateMap<CompanyEntity, CompanyViewModel>();
            CreateMap<LeadEntity, LeadViewModel>();
            CreateMap<InsuranceTypeEntity, InsuranceTypeViewModel>();
            CreateMap<LeadStatusEntity, LeadStatusViewModel>();
            CreateMap<CountryEntity, CountryViewModel>();
            CreateMap<StateEntity, StateViewModel>();
            CreateMap<CustomerEntity, CustomerViewModel>();
            CreateMap<PolicyDetailsEntity, PolicyBasicDetailsViewModel>()
                .ForMember(dest => dest.PolicyStartDate, opt => opt.MapFrom(src => src.PolicyStartDate))
                .ForMember(dest => dest.PolicyDueDate, opt => opt.MapFrom(src => src.PolicyDueDate))
                .ForMember(dest => dest.PolicyTermYears, opt => opt.MapFrom(src => src.PolicyTermYears ?? 1));
            CreateMap<PolicyVehicleDetailsEntity, PolicyVehicleDetailsViewModel>();
            CreateMap<PolicyPaymentDetailsEntity, PolicyPaymentDetailsViewModel>();
            CreateMap<FirePolicyRiskDetailsEntity, FirePolicyRiskDetailsViewModel>();
            CreateMap<BurglaryPolicyRiskDetailsEntity, BurglaryPolicyRiskDetailsViewModel>();
            #endregion
        }
    }
}
