using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Tenant contract for employee agency-role assignment, lookup, removal, and role usage checks.
    /// </summary>
    public interface IAgencyUserRoleService
    {
        #region Contract
        /// <summary>
        /// Returns active, non-deleted agency roles in alphabetical order for a new assignment.
        /// </summary>
        Task<IReadOnlyList<AgencyRoleLookupDto>> GetAvailableRolesAsync();

        /// <summary>
        /// Returns the current assignment for one employee, including an inactive retained role, or null when unassigned.
        /// </summary>
        Task<AgencyUserRoleDto?> GetAssignedRoleAsync(int userId);

        /// <summary>
        /// Returns current assignments for the supplied employee ids in one tenant query.
        /// </summary>
        Task<IReadOnlyList<AgencyUserRoleDto>> GetAssignedRolesByUserIdsAsync(IReadOnlyCollection<int> userIds);

        /// <summary>
        /// Creates or replaces the current mapping and writes the matching audit row in one tenant transaction.
        /// </summary>
        Task<AgencyUserRoleAssignmentResult> AssignRoleAsync(AgencyUserRoleAssignmentDto dto);

        /// <summary>
        /// Removes the current mapping and writes a RoleUnassigned audit row when the original token matches.
        /// </summary>
        Task<AgencyUserRoleAssignmentResult> RemoveRoleAsync(
            int userId,
            int actorUserId,
            byte[]? originalRowVersion,
            bool originallyAssigned,
            string? removalReason = null);

        /// <summary>
        /// True when at least one current mapping exists for the role, including mappings retained for inactive employees.
        /// </summary>
        Task<bool> HasAssignedEmployeesAsync(int roleId);

        /// <summary>
        /// Returns the number of current mappings for the role.
        /// </summary>
        Task<int> CountAssignedEmployeesAsync(int roleId);

        /// <summary>
        /// Returns Master UserIds currently mapped to the role.
        /// </summary>
        Task<IReadOnlyList<int>> GetAssignedUserIdsAsync(int roleId);

        /// <summary>
        /// Returns current mapping counts for the supplied role ids in one grouped tenant query.
        /// </summary>
        Task<IReadOnlyDictionary<int, int>> GetAssignedCountsByRoleIdsAsync(IReadOnlyCollection<int> roleIds);

        /// <summary>
        /// Loads one employee's assignment, assigned role, and stored permission grants in a bounded tenant read.
        /// A missing mapping returns an unassigned snapshot. A missing or deleted role is reported without repairing data.
        /// </summary>
        Task<EmployeeRolePermissionSnapshotDto> GetEmployeeRolePermissionSnapshotAsync(int userId);
        #endregion
    }
}
