namespace InsuranceSys.Domain.Enums
{
    /// <summary>
    /// Three-state employee permission decision. Inherit has no database row.
    /// </summary>
    public enum EmployeePermissionOverrideState
    {
        /// <summary>Follow the assigned role. No override row is stored.</summary>
        Inherit = 0,

        /// <summary>Explicit allow. Stored as IsAllowed = true even when the role already grants the permission.</summary>
        Allow = 1,

        /// <summary>Explicit deny. Stored as IsAllowed = false even when the role does not grant the permission.</summary>
        Deny = 2
    }
}
