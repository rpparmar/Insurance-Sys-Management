namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Tenant assignment, role status, and stored grants used to resolve employee permissions.
    /// </summary>
    public sealed class EmployeeRolePermissionSnapshotDto
    {
        /// <summary>Master AgencyUsers.UserId.</summary>
        public int UserId { get; init; }

        /// <summary>True when a current AgencyUserRoles mapping exists.</summary>
        public bool HasAssignment { get; init; }

        /// <summary>Assigned agency role id when a mapping exists.</summary>
        public int? RoleId { get; init; }

        /// <summary>Assigned role name when the role row can be read.</summary>
        public string? RoleName { get; init; }

        /// <summary>True when the assigned role row exists and is active.</summary>
        public bool RoleIsActive { get; init; }

        /// <summary>True when the assigned role row exists and is soft-deleted.</summary>
        public bool RoleIsDeleted { get; init; }

        /// <summary>True when a mapping exists but the role row is missing.</summary>
        public bool RoleIsMissing { get; init; }

        /// <summary>Canonical permission codes stored for the assigned role, including obsolete codes.</summary>
        public IReadOnlyList<string> GrantedPermissionCodes { get; init; } = [];
    }
}
