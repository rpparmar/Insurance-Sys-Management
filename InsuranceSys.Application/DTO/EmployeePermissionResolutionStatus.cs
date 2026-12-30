namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Primary outcome of employee permission resolution.
    /// Additional eligibility issues are listed in resolution warnings.
    /// </summary>
    public enum EmployeePermissionResolutionStatus
    {
        /// <summary>The employee is active and inherits permissions from an active assigned role.</summary>
        Eligible = 0,

        /// <summary>The employee account is inactive. Effective permissions are empty.</summary>
        EmployeeInactive = 1,

        /// <summary>The employee has no agency role assignment. Effective permissions are empty.</summary>
        Unassigned = 2,

        /// <summary>The assigned role is inactive. Configured grants stay visible. Effective permissions are empty.</summary>
        RoleInactive = 3,

        /// <summary>The mapping points to a missing or deleted role. Effective permissions are empty.</summary>
        RoleUnavailable = 4,

        /// <summary>Stored grants are obsolete or miss current prerequisites.</summary>
        InvalidConfiguration = 5
    }
}
