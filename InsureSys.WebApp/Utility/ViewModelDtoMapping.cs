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
            CreateMap<CompanyViewModel, CompanyEntity>();
            CreateMap<AgencyRoleViewModel, AgencyRoleEntity>()
                .ForMember(dest => dest.IsActive, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedOn, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedOn, opt => opt.Ignore());
            CreateMap<InsuranceTypeViewModel, InsuranceTypeEntity>();
            CreateMap<LeadStatusViewModel, LeadStatusEntity>();
            CreateMap<CountryViewModel, CountryEntity>();
            CreateMap<StateViewModel, StateEntity>();
            CreateMap<CustomerViewModel, CustomerEntity>()
                .ForMember(dest => dest.EncryptedCustomerId, opt => opt.Ignore())
                .ForMember(dest => dest.AssignedTo, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.AgencyID, opt => opt.Ignore())
                .ForMember(dest => dest.LeadID, opt => opt.Ignore())
                .ForMember(dest => dest.IsActive, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedOn, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedOn, opt => opt.Ignore());
            CreateMap<PolicyBasicDetailsViewModel, PolicyDetailsEntity>();
            CreateMap<PolicyVehicleDetailsViewModel, PolicyVehicleDetailsEntity>();
            CreateMap<PolicyPaymentDetailsViewModel, PolicyPaymentDetailsEntity>();
            CreateMap<FirePolicyRiskDetailsViewModel, FirePolicyRiskDetailsEntity>();
            CreateMap<BurglaryPolicyRiskDetailsViewModel, BurglaryPolicyRiskDetailsEntity>();
            CreateMap<WorkmenCompPolicyRiskDetailsViewModel, PolicyWorkmenCompDetailsEntity>();
            #endregion

            #region DTO to ViewModel
            CreateMap<UsersEntity, UsersViewModel>();
            CreateMap<CompanyEntity, CompanyViewModel>();
            CreateMap<AgencyRoleEntity, AgencyRoleViewModel>()
                .ForMember(dest => dest.IsEditMode, opt => opt.Ignore());
            CreateMap<LeadEntity, LeadViewModel>();
            CreateMap<InsuranceTypeEntity, InsuranceTypeViewModel>();
            CreateMap<LeadStatusEntity, LeadStatusViewModel>();
            CreateMap<CountryEntity, CountryViewModel>();
            CreateMap<StateEntity, StateViewModel>();
            CreateMap<CustomerEntity, CustomerViewModel>();
            CreateMap<PolicyDetailsEntity, PolicyBasicDetailsViewModel>();
            CreateMap<PolicyVehicleDetailsEntity, PolicyVehicleDetailsViewModel>();
            CreateMap<PolicyPaymentDetailsEntity, PolicyPaymentDetailsViewModel>();
            CreateMap<FirePolicyRiskDetailsEntity, FirePolicyRiskDetailsViewModel>();
            CreateMap<BurglaryPolicyRiskDetailsEntity, BurglaryPolicyRiskDetailsViewModel>();
            CreateMap<PolicyWorkmenCompDetailsEntity, WorkmenCompPolicyRiskDetailsViewModel>();
            #endregion
        }
    }
}
