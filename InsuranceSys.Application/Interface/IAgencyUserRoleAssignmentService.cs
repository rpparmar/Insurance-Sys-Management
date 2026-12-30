using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Cross-database orchestration for employee role assignment. Master identity stays in the Master database.
    /// </summary>
    public interface IAgencyUserRoleAssignmentService
    {
        #region Contract
        /// <summary>
        /// Loads active roles and the current assignment for the Add or Edit Sub User form.
        /// </summary>
        Task<(IReadOnlyList<AgencyRoleLookupDto> AvailableRoles, AgencyUserRoleDto? CurrentAssignment)> GetFormAssignmentAsync(int? userId);

        /// <summary>
        /// Validates the employee in Master, then assigns or replaces the tenant mapping.
        /// </summary>
        Task<AgencyUserRoleAssignmentResult> AssignForEmployeeAsync(
            int agencyId,
            int actorUserId,
            AgencyUserRoleAssignmentDto dto);

        /// <summary>
        /// Validates the employee in Master, then removes the tenant mapping.
        /// </summary>
        Task<AgencyUserRoleAssignmentResult> RemoveForEmployeeAsync(
            int agencyId,
            int actorUserId,
            int userId,
            byte[]? originalRowVersion,
            bool originallyAssigned);

        /// <summary>
        /// After a confirmed Master delete, removes the tenant mapping. A missing mapping is treated as success.
        /// </summary>
        Task<AgencyUserRoleAssignmentResult> CleanupDeletedEmployeeAsync(int agencyId, int actorUserId, int userId);

        /// <summary>
        /// Removes mappings whose Master employees are deleted or no longer members of this agency.
        /// </summary>
        Task<int> ReconcileStaleMappingsAsync(int agencyId, int actorUserId, int? roleId = null);

        /// <summary>
        /// Enriches one Sub Users grid page with assigned role names. Empty pages skip the tenant lookup.
        /// </summary>
        Task EnrichSubUserGridAsync(IList<Dictionary<string, object>> rows);
        #endregion
    }
}
