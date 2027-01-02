using InsuranceSys.Application.DTO;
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
        /// <summary>
        /// Inserts a new customer and stores its encrypted identifier in one tenant transaction.
        /// </summary>
        Task<int> CreateCustomerWithEncryptedIdAsync(CustomerEntity customer, Func<int, string> encryptId);
        Task<CustomerEntity?> GetCustomerByIdAsync(int customerId);
        /// <summary>
        /// Loads a non-deleted customer scoped to the verified agency (allowing legacy null AgencyID).
        /// </summary>
        Task<CustomerEntity?> GetCustomerByIdAsync(int customerId, int agencyId);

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
        /// Agency-scoped variant of <see cref="FindByMobileAndFirstNameAsync(string, string, CancellationToken)"/>.
        /// </summary>
        Task<int?> FindByMobileAndFirstNameAsync(string mobile, string firstName, int? agencyId, CancellationToken cancellationToken = default);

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
        /// <summary>
        /// Updates only the authorized field groups on a non-deleted same-agency customer.
        /// Returns 1 when updated, 0 when missing, wrong agency, or assignment conflict.
        /// </summary>
        Task<int> UpdateCustomerTargetedAsync(CustomerUpdateRequest request);
        /// <summary>
        /// Changes only AssignedTo when the stored nullable assignment still matches <paramref name="originalAssignee"/>.
        /// </summary>
        Task<int> AssignCustomerAsync(int customerId, int agencyId, int? originalAssignee, int newAssignee);
        Task UpdateEncryptedIdAsync(int customerId, string encryptedCustomerId);
        /// <summary>Soft-deletes the customer (sets <c>IsDeleted</c>). Returns rows affected (0 or 1).</summary>
        Task<int> DeleteAsync(int customerId);
        /// <summary>Agency-scoped soft-delete. Returns rows affected (0 or 1).</summary>
        Task<int> DeleteAsync(int customerId, int agencyId);

        /// <summary>
        /// Sets <c>IsActive</c> for a non-deleted customer.
        /// Returns rows affected (0 when the customer does not exist).
        /// </summary>
        Task<int> UpdateStatusAsync(int customerId, bool isActive);
        /// <summary>Agency-scoped status update. Returns rows affected (0 when missing or wrong agency).</summary>
        Task<int> UpdateStatusAsync(int customerId, bool isActive, int agencyId);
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
