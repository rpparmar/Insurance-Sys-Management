namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Loaded employee override configuration, including concurrency tokens and calculated access.
    /// </summary>
    public sealed class EmployeePermissionConfigurationDto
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

        /// <summary>Assigned role name, Unassigned, or Unavailable.</summary>
        public string AssignedRoleName { get; init; } = string.Empty;

        /// <summary>True when the assigned role exists and is active.</summary>
        public bool AssignedRoleIsActive { get; init; }

        /// <summary>True when the employee, assignment, and role allow normal editing.</summary>
        public bool CanEdit { get; init; }

        /// <summary>True when a confirmed complete reset is allowed for an inactive employee or role.</summary>
        public bool CanReset { get; init; }

        /// <summary>Assignment concurrency token.</summary>
        public byte[] AssignmentRowVersion { get; init; } = [];

        /// <summary>Assigned role concurrency token.</summary>
        public byte[] RoleRowVersion { get; init; } = [];

        /// <summary>Override collection revision captured with the loaded rows.</summary>
        public long OverrideRevision { get; init; }

        /// <summary>Catalogue fingerprint captured with the loaded configuration.</summary>
        public string CatalogueVersion { get; init; } = string.Empty;

        /// <summary>Stored overrides, including obsolete codes.</summary>
        public IReadOnlyList<EmployeePermissionOverrideDto> Overrides { get; init; } = [];

        /// <summary>Calculated permissions after role grants, overrides, eligibility, and dependencies.</summary>
        public EmployeeEffectivePermissions Permissions { get; init; } = new();
    }
}
