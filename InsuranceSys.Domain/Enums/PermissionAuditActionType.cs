namespace InsuranceSys.Domain.Enums
{
    /// <summary>
    /// Permission audit action names stored in AgencyPermissionAuditLog.ActionType.
    /// </summary>
    public static class PermissionAuditActionType
    {
        /// <summary>A permission was added to a role.</summary>
        public const string PermissionGranted = "PermissionGranted";

        /// <summary>A permission was removed from a role.</summary>
        public const string PermissionRevoked = "PermissionRevoked";

        /// <summary>A new role was created from an existing role as a one-time copy.</summary>
        public const string RoleCloned = "RoleCloned";

        /// <summary>Audit previous or new value when the permission was not granted.</summary>
        public const string NotGranted = "NotGranted";

        /// <summary>Audit previous or new value when the permission was granted.</summary>
        public const string Granted = "Granted";

        /// <summary>An employee permission was explicitly allowed.</summary>
        public const string EmployeePermissionAllowed = "EmployeePermissionAllowed";

        /// <summary>An employee permission was explicitly denied.</summary>
        public const string EmployeePermissionDenied = "EmployeePermissionDenied";

        /// <summary>An employee permission was restored to inheritance.</summary>
        public const string EmployeePermissionInherited = "EmployeePermissionInherited";

        /// <summary>Every employee override was removed in one confirmed reset.</summary>
        public const string EmployeePermissionOverridesReset = "EmployeePermissionOverridesReset";

        /// <summary>Audit previous or new value when the employee inherits the role.</summary>
        public const string Inherit = "Inherit";

        /// <summary>Audit previous or new value when the employee has an explicit allow.</summary>
        public const string Allow = "Allow";

        /// <summary>Audit previous or new value when the employee has an explicit deny.</summary>
        public const string Deny = "Deny";
    }
}
