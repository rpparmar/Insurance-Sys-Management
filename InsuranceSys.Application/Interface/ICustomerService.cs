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
        /// The non-deleted customer for that LeadID, choosing the smallest CustomerID, or null.
        /// </summary>
        Task<CustomerEntity?> GetCustomerByLeadIdAsync(int leadId);

        /// <summary>
        /// The smallest CustomerID for a non-deleted customer with this mobile and first name, or null.
        /// Mobile is compared as digits only. First name is trimmed and compared without regard to case.
        /// </summary>
        Task<int?> FindByMobileAndFirstNameAsync(string mobile, string firstName, CancellationToken cancellationToken = default);

        /// <summary>
        /// True when a non-deleted policy in this tenant already uses the policy number.
        /// The comparison is trimmed and ignores case.
        /// </summary>
        Task<bool> PolicyNumberExistsAsync(string policyNumber, CancellationToken cancellationToken = default);

        /// <summary>
        /// Runs one imported row's inserts in a single database transaction.
        /// A failure rolls that row back and leaves the context clear for the next row.
        /// </summary>
        Task ExecuteWriteTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default);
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

        /// <summary>Inserts the Workmen's Compensation row for a policy and returns its identity.</summary>
        Task<int> AddPolicyWorkmenCompDetails(PolicyWorkmenCompDetailsEntity details);

        /// <summary>Updates the Workmen's Compensation row for a policy. The row is found by PolicyId.</summary>
        Task UpdatePolicyWorkmenCompDetailsAsync(PolicyWorkmenCompDetailsEntity details);

        /// <summary>Loads the Workmen's Compensation row for a policy, or null when none has been saved.</summary>
        Task<PolicyWorkmenCompDetailsEntity?> GetPolicyWorkmenCompDetailsByPolicyAsync(int policyId);
    }
}
