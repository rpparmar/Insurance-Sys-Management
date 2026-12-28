using AutoMapper;
using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;

namespace Insurancesys.web.PolicyForms
{
    /// <summary>Shared persist helpers for policy basic, payment, vehicle, Fire or Burglary risk rows, and Workmen's Compensation rows.</summary>
    public sealed class PolicyFormPersistence(ICustomerService customerService, IMapper mapper)
    {
        private readonly ICustomerService _customerService = customerService;
        private readonly IMapper _mapper = mapper;

        /// <summary>
        /// Copies posted basic details for insert/update without mutating the posted model.
        /// When start date and term are both present, the due date is start date plus that many calendar years, minus one day.
        /// </summary>
        public static PolicyBasicDetailsViewModel CopyForSave(
            PolicyBasicDetailsViewModel source,
            int customerId,
            int insuranceTypeId)
        {
            var dueDate = source.PolicyDueDate;
            if (source.PolicyStartDate is DateTime startDate && source.PolicyTermYears is int termYears)
                dueDate = startDate.AddYears(termYears).AddDays(-1);

            return new PolicyBasicDetailsViewModel
            {
                CustomerID = customerId,
                PolicyId = source.PolicyId,
                InsuranceTypeID = insuranceTypeId,
                PolicyNumber = source.PolicyNumber,
                PolicyStartDate = source.PolicyStartDate,
                PolicyDueDate = dueDate,
                PolicyTermYears = source.PolicyTermYears,
                Company = source.Company,
                GrosssPremium = source.GrosssPremium,
                NetPremium = source.NetPremium,
                ODPremium = source.ODPremium,
                NCB = source.NCB,
                Dealer = source.Dealer,
                SM = source.SM,
                RenewalWhatsAppEnabled = source.RenewalWhatsAppEnabled,
                CreatedOn = DateTime.UtcNow,
                UpdatedOn = DateTime.UtcNow,
                IsActive = true
            };
        }

        /// <summary>Inserts or updates <c>PolicyDetails</c> and returns the persisted policy id. A new row stores <paramref name="agencyId"/>.</summary>
        public async Task<int> SaveBasicDetailsAsync(PolicyBasicDetailsViewModel basic, int? agencyId)
        {
            var entity = _mapper.Map<PolicyDetailsEntity>(basic);
            if (basic.PolicyId > 0)
            {
                await _customerService.UpdatePolicyDetailsAsync(entity);
                return entity.PolicyId;
            }

            entity.AgencyID = agencyId;
            return await _customerService.AddPolicyDetails(entity);
        }

        /// <summary>Inserts or updates payment details when a view model is posted. A new row stores <paramref name="agencyId"/>.</summary>
        public async Task SavePaymentAsync(int policyId, PolicyPaymentDetailsViewModel? payment, int? agencyId)
        {
            if (payment == null || policyId <= 0)
                return;

            var entity = _mapper.Map<PolicyPaymentDetailsEntity>(payment);
            if (entity == null)
                return;

            entity.PolicyId = policyId;
            var existing = await _customerService.GetPolicyPaymentsByPollicyAsync(policyId);
            if (existing != null)
                await _customerService.UpdatePolicyPaymentDetailsAsync(entity);
            else
            {
                entity.AgencyID = agencyId;
                await _customerService.AddPolicyPaymentDetails(entity);
            }
        }

        /// <summary>Inserts or updates vehicle details when a view model is posted. A new row stores <paramref name="agencyId"/>.</summary>
        public async Task SaveVehicleAsync(int policyId, PolicyVehicleDetailsViewModel? vehicle, int? agencyId)
        {
            if (vehicle == null || policyId <= 0)
                return;

            var entity = _mapper.Map<PolicyVehicleDetailsEntity>(vehicle);
            if (entity == null)
                return;

            entity.PolicyId = policyId;
            var existing = await _customerService.GetVehicleDetailsByPollicyAsync(policyId);
            if (existing != null)
                await _customerService.UpdateVehicleDetailsAsync(entity);
            else
            {
                entity.AgencyID = agencyId;
                await _customerService.AddVehicleDetails(entity);
            }
        }

        /// <summary>Maps stored vehicle details for a policy, if any.</summary>
        public async Task<PolicyVehicleDetailsViewModel?> LoadVehicleAsync(int policyId)
        {
            var vehicle = await _customerService.GetVehicleDetailsByPollicyAsync(policyId);
            return vehicle != null ? _mapper.Map<PolicyVehicleDetailsViewModel>(vehicle) : null;
        }

        /// <summary>Inserts or updates the Fire risk row when a view model is posted.</summary>
        public async Task SaveFireRiskAsync(int policyId, FirePolicyRiskDetailsViewModel? risk)
        {
            if (risk == null || policyId <= 0)
                return;

            var entity = _mapper.Map<FirePolicyRiskDetailsEntity>(risk);
            if (entity == null)
                return;

            entity.PolicyId = policyId;
            var existing = await _customerService.GetFirePolicyRiskDetailsByPolicyAsync(policyId);
            if (existing != null)
                await _customerService.UpdateFirePolicyRiskDetailsAsync(entity);
            else
                await _customerService.AddFirePolicyRiskDetails(entity);
        }

        /// <summary>Maps the stored Fire risk row for a policy, or null when none exists.</summary>
        public async Task<FirePolicyRiskDetailsViewModel?> LoadFireRiskAsync(int policyId)
        {
            var risk = await _customerService.GetFirePolicyRiskDetailsByPolicyAsync(policyId);
            return risk != null ? _mapper.Map<FirePolicyRiskDetailsViewModel>(risk) : null;
        }

        /// <summary>Inserts or updates the Burglary risk row when a view model is posted.</summary>
        public async Task SaveBurglaryRiskAsync(int policyId, BurglaryPolicyRiskDetailsViewModel? risk)
        {
            if (risk == null || policyId <= 0)
                return;

            var entity = _mapper.Map<BurglaryPolicyRiskDetailsEntity>(risk);
            if (entity == null)
                return;

            entity.PolicyId = policyId;
            var existing = await _customerService.GetBurglaryPolicyRiskDetailsByPolicyAsync(policyId);
            if (existing != null)
                await _customerService.UpdateBurglaryPolicyRiskDetailsAsync(entity);
            else
                await _customerService.AddBurglaryPolicyRiskDetails(entity);
        }

        /// <summary>Maps the stored Burglary risk row for a policy, or null when none exists.</summary>
        public async Task<BurglaryPolicyRiskDetailsViewModel?> LoadBurglaryRiskAsync(int policyId)
        {
            var risk = await _customerService.GetBurglaryPolicyRiskDetailsByPolicyAsync(policyId);
            return risk != null ? _mapper.Map<BurglaryPolicyRiskDetailsViewModel>(risk) : null;
        }

        /// <summary>Inserts or updates the Workmen's Compensation row when a view model is posted.</summary>
        public async Task SaveWorkmenCompAsync(int policyId, WorkmenCompPolicyRiskDetailsViewModel? details)
        {
            if (details == null || policyId <= 0)
                return;

            if (!details.IncludesContractWorkers)
                details.ContractorName = null;
            else if (!string.IsNullOrWhiteSpace(details.ContractorName))
                details.ContractorName = details.ContractorName.Trim();

            var entity = _mapper.Map<PolicyWorkmenCompDetailsEntity>(details);
            if (entity == null)
                return;

            entity.PolicyId = policyId;
            var existing = await _customerService.GetPolicyWorkmenCompDetailsByPolicyAsync(policyId);
            if (existing != null)
                await _customerService.UpdatePolicyWorkmenCompDetailsAsync(entity);
            else
                await _customerService.AddPolicyWorkmenCompDetails(entity);
        }

        /// <summary>Maps the stored Workmen's Compensation row for a policy, or null when none exists.</summary>
        public async Task<WorkmenCompPolicyRiskDetailsViewModel?> LoadWorkmenCompAsync(int policyId)
        {
            var details = await _customerService.GetPolicyWorkmenCompDetailsByPolicyAsync(policyId);
            return details != null ? _mapper.Map<WorkmenCompPolicyRiskDetailsViewModel>(details) : null;
        }
    }
}
