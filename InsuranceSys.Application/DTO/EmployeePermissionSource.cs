namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Why one catalogue permission is effective or unavailable for an employee.
    /// </summary>
    public enum EmployeePermissionSource
    {
        /// <summary>The assigned role grants the permission and no override replaces that grant.</summary>
        InheritedAllow = 0,

        /// <summary>The assigned role does not grant the permission and no override allows it.</summary>
        InheritedNotGranted = 1,

        /// <summary>The employee has an explicit Allow.</summary>
        ExplicitAllow = 2,

        /// <summary>The employee has an explicit Deny.</summary>
        ExplicitDeny = 3,

        /// <summary>A configured grant or Allow is missing one or more prerequisites.</summary>
        MissingPrerequisite = 4,

        /// <summary>The employee account is inactive.</summary>
        EmployeeInactive = 5,

        /// <summary>The assigned role is inactive.</summary>
        RoleInactive = 6,

        /// <summary>The employee has no agency role assignment.</summary>
        Unassigned = 7,

        /// <summary>The mapping points to a missing or deleted role.</summary>
        RoleUnavailable = 8
    }
}
