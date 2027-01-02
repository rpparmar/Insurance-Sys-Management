using System.Collections.Frozen;

namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Read-only employee permission resolution. Catalogue display metadata is not copied here.
    /// Phase 10 can extend this result with employee-specific overrides without replacing the type.
    /// </summary>
    public sealed class EmployeeEffectivePermissions
    {
        /// <summary>Master AgencyUsers.UserId.</summary>
        public int UserId { get; init; }

        /// <summary>Employee display name.</summary>
        public string EmployeeDisplayName { get; init; } = string.Empty;

        /// <summary>Login username.</summary>
        public string Username { get; init; } = string.Empty;

        /// <summary>True when the employee account is active.</summary>
        public bool EmployeeIsActive { get; init; }

        /// <summary>Assigned role id, or null when unassigned.</summary>
        public int? AssignedRoleId { get; init; }

        /// <summary>Assigned role name, or Unassigned.</summary>
        public string AssignedRoleName { get; init; } = string.Empty;

        /// <summary>True when the assigned role exists and is active.</summary>
        public bool AssignedRoleIsActive { get; init; }

        /// <summary>True when a non-deleted assigned role can be opened for role-level permission management.</summary>
        public bool HasManageableRole { get; init; }

        /// <summary>Primary resolution status.</summary>
        public EmployeePermissionResolutionStatus ResolutionStatus { get; init; }

        /// <summary>Recognized role grants before eligibility and prerequisite evaluation.</summary>
        public FrozenSet<string> ConfiguredRolePermissions { get; init; } = FrozenSet<string>.Empty;

        /// <summary>Recognized explicit Allow codes before eligibility and prerequisite evaluation.</summary>
        public FrozenSet<string> ExplicitAllowPermissions { get; init; } = FrozenSet<string>.Empty;

        /// <summary>Recognized explicit Deny codes.</summary>
        public FrozenSet<string> ExplicitDenyPermissions { get; init; } = FrozenSet<string>.Empty;

        /// <summary>Permissions the employee currently has after overrides, eligibility, and dependencies.</summary>
        public FrozenSet<string> EffectivePermissions { get; init; } = FrozenSet<string>.Empty;

        /// <summary>Obsolete stored override codes that are excluded from effective access.</summary>
        public IReadOnlyList<string> ObsoleteOverrideCodes { get; init; } = [];

        /// <summary>Per-permission resolution details for every registered catalogue permission.</summary>
        public IReadOnlyList<EmployeePermissionDetail> PermissionDetails { get; init; } = [];

        /// <summary>Administrative warnings for eligibility, obsolete grants, and missing prerequisites.</summary>
        public IReadOnlyList<string> ResolutionWarnings { get; init; } = [];
    }
}
