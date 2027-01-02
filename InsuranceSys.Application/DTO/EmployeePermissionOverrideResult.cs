namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of loading, saving, or resetting employee permission overrides.
    /// </summary>
    public enum EmployeePermissionOverrideStatus
    {
        /// <summary>Overrides were inserted, updated, or removed.</summary>
        Success = 0,

        /// <summary>A confirmed complete reset restored inheritance.</summary>
        Reset = 1,

        /// <summary>The submitted snapshot matched the stored collection.</summary>
        NoChanges = 2,

        /// <summary>The employee is missing, deleted, or not a member of this agency.</summary>
        MissingEmployee = 3,

        /// <summary>The employee is not eligible for the requested change.</summary>
        IneligibleEmployee = 4,

        /// <summary>The employee has no current assignment.</summary>
        MissingAssignment = 5,

        /// <summary>The assigned role is inactive, missing, or deleted.</summary>
        InactiveRole = 6,

        /// <summary>A submitted code or state is not valid.</summary>
        InvalidSelection = 7,

        /// <summary>An explicit Allow is missing one or more prerequisites.</summary>
        DependencyError = 8,

        /// <summary>The assignment token or revision does not match.</summary>
        StaleAssignment = 9,

        /// <summary>The role token does not match.</summary>
        StaleRole = 10,

        /// <summary>The override collection revision does not match.</summary>
        StaleOverride = 11,

        /// <summary>The catalogue version does not match.</summary>
        StaleCatalogue = 12,

        /// <summary>The request is missing a required identifier, token, or complete snapshot.</summary>
        InvalidRequest = 13,

        /// <summary>The tenant write failed and was rolled back.</summary>
        PersistenceFailure = 14
    }

    /// <summary>
    /// Result of an override save or reset, including fresh tokens and change counts.
    /// </summary>
    public sealed class EmployeePermissionOverrideResult
    {
        /// <summary>Creates a result for the given status.</summary>
        public EmployeePermissionOverrideResult(
            EmployeePermissionOverrideStatus status,
            int allowedCount = 0,
            int deniedCount = 0,
            int inheritedCount = 0,
            long overrideRevision = 0,
            byte[]? assignmentRowVersion = null,
            byte[]? roleRowVersion = null,
            EmployeeEffectivePermissions? permissions = null,
            string? message = null)
        {
            Status = status;
            AllowedCount = allowedCount;
            DeniedCount = deniedCount;
            InheritedCount = inheritedCount;
            OverrideRevision = overrideRevision;
            AssignmentRowVersion = assignmentRowVersion ?? [];
            RoleRowVersion = roleRowVersion ?? [];
            Permissions = permissions;
            Message = message;
        }

        /// <summary>What happened.</summary>
        public EmployeePermissionOverrideStatus Status { get; }

        /// <summary>Number of overrides inserted or changed to Allow.</summary>
        public int AllowedCount { get; }

        /// <summary>Number of overrides inserted or changed to Deny.</summary>
        public int DeniedCount { get; }

        /// <summary>Number of overrides restored to Inherit.</summary>
        public int InheritedCount { get; }

        /// <summary>Override collection revision after the write, or the current revision when nothing changed.</summary>
        public long OverrideRevision { get; }

        /// <summary>Assignment token after the write.</summary>
        public byte[] AssignmentRowVersion { get; }

        /// <summary>Role token after the write.</summary>
        public byte[] RoleRowVersion { get; }

        /// <summary>Recalculated permissions after a successful write.</summary>
        public EmployeeEffectivePermissions? Permissions { get; }

        /// <summary>Actionable rejection text when the operation did not succeed.</summary>
        public string? Message { get; }

        /// <summary>True when the write succeeded, reset, or detected no changes.</summary>
        public bool Succeeded => Status is EmployeePermissionOverrideStatus.Success
            or EmployeePermissionOverrideStatus.Reset
            or EmployeePermissionOverrideStatus.NoChanges;
    }
}
