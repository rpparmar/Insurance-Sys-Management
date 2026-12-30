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
    }
}
