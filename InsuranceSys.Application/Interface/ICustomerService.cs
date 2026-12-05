using InsuranceSys.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Application.Interface
{
    public interface ICustomerService
    {
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);

        Task<int> AddCustomer(CustomerEntity customer);
        Task<CustomerEntity?> GetCustomerByIdAsync(int customerId);

        /// <summary>
        /// The first non-deleted customer whose LeadID matches, or null when this lead is not yet a customer.
        /// </summary>
        Task<CustomerEntity?> GetCustomerByLeadIdAsync(int leadId);
        Task<CustomerEntity?> UpdateCustomerAsync(CustomerEntity customer);
        Task UpdateEncryptedIdAsync(int customerId, string encryptedCustomerId);
        /// <summary>Soft-deletes the customer (sets <c>IsDeleted</c>). Returns rows affected (0 or 1).</summary>
        Task<int> DeleteAsync(int customerId);

        /// <summary>
        /// Sets <c>IsActive</c> for a non-deleted customer.
        /// Returns rows affected (0 when the customer does not exist).
        /// </summary>
        Task<int> UpdateStatusAsync(int customerId, bool isActive);
        Task<bool> SoftDeletePolicyAsync(int policyId, int customerId);
        Task<int> AddPolicyDetails(PolicyDetailsEntity policyDetails);
        Task<int> AddVehicleDetails(PolicyVehicleDetailsEntity vehicleDetails);
        Task<int> AddPolicyPaymentDetails(PolicyPaymentDetailsEntity policyPayment);
        Task<List<PolicyDetailsEntity>> GetPolicyDetailsByCustomerAsync(int customerId);
        Task UpdatePolicyDetailsAsync(PolicyDetailsEntity policyDetails);
        Task UpdateVehicleDetailsAsync(PolicyVehicleDetailsEntity vehicleDetails);
        Task UpdatePolicyPaymentDetailsAsync(PolicyPaymentDetailsEntity policyPayment);
        Task<PolicyVehicleDetailsEntity?> GetVehicleDetailsByPollicyAsync(int policyId);
        Task<PolicyPaymentDetailsEntity?> GetPolicyPaymentsByPollicyAsync(int policyId);

        /// <summary>Inserts the Fire risk row for a policy and returns its identity.</summary>
        Task<int> AddFirePolicyRiskDetails(FirePolicyRiskDetailsEntity risk);

        /// <summary>Updates the Fire risk row for a policy. The row is found by PolicyId.</summary>
        Task UpdateFirePolicyRiskDetailsAsync(FirePolicyRiskDetailsEntity risk);

        /// <summary>Loads the Fire risk row for a policy, or null when none has been saved.</summary>
        Task<FirePolicyRiskDetailsEntity?> GetFirePolicyRiskDetailsByPolicyAsync(int policyId);

        /// <summary>Inserts the Burglary risk row for a policy and returns its identity.</summary>
        Task<int> AddBurglaryPolicyRiskDetails(BurglaryPolicyRiskDetailsEntity risk);

        /// <summary>Updates the Burglary risk row for a policy. The row is found by PolicyId.</summary>
        Task UpdateBurglaryPolicyRiskDetailsAsync(BurglaryPolicyRiskDetailsEntity risk);

        /// <summary>Loads the Burglary risk row for a policy, or null when none has been saved.</summary>
        Task<BurglaryPolicyRiskDetailsEntity?> GetBurglaryPolicyRiskDetailsByPolicyAsync(int policyId);
    }
}
