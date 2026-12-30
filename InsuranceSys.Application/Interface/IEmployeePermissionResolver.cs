using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Resolves the permissions an employee inherits from the current role assignment.
    /// Shared cache reuse, when enabled, still verifies Master membership and current tenant versions first.
    /// Phase 11C can resolve the signed-in employee without accepting a browser-selected identity.
    /// </summary>
    public interface IEmployeePermissionResolver
    {
        #region Contract
        /// <summary>
        /// Resolves permissions for one employee of the current agency.
        /// Repeated calls for the same agency and employee reuse the request-scoped result.
        /// </summary>
        Task<EmployeePermissionResolutionResult> ResolveAsync(
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Drops the request-scoped result for one employee after a committed override or assignment change.
        /// </summary>
        void Invalidate(int agencyId, int employeeUserId);
        #endregion
    }
}
