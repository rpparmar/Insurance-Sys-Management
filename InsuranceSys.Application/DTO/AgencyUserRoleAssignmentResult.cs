namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of an employee role assignment, replacement, or removal.
    /// </summary>
    public enum AgencyUserRoleAssignmentStatus
    {
        /// <summary>A new mapping was created.</summary>
        Assigned = 0,

        /// <summary>An existing mapping was replaced with a different role.</summary>
        Reassigned = 1,

        /// <summary>The mapping was removed.</summary>
        Removed = 2,

        /// <summary>The submitted role matches the stored mapping. No write occurred.</summary>
        Unchanged = 3,

        /// <summary>The employee id is missing or not a valid sub user of this agency.</summary>
        InvalidEmployee = 4,

        /// <summary>The employee is not a member of the signed-in agency.</summary>
        InvalidMembership = 5,

        /// <summary>The selected role is missing, inactive, or deleted.</summary>
        InvalidRole = 6,

        /// <summary>The submitted mapping token does not match the stored assignment.</summary>
        ConcurrencyConflict = 7,

        /// <summary>The tenant write failed.</summary>
        PersistenceFailure = 8,

        /// <summary>The request is missing a required identifier, actor, or intent.</summary>
        InvalidRequest = 9
    }

    /// <summary>
    /// Result of an employee role assignment operation.
    /// </summary>
    public sealed class AgencyUserRoleAssignmentResult
    {
        /// <summary>Creates a result for the given status.</summary>
        public AgencyUserRoleAssignmentResult(
            AgencyUserRoleAssignmentStatus status,
            int userId = 0,
            int roleId = 0,
            string? roleName = null,
            byte[]? rowVersion = null,
            string? message = null)
        {
            Status = status;
            UserId = userId;
            RoleId = roleId;
            RoleName = roleName;
            RowVersion = rowVersion ?? [];
            Message = message;
        }

        /// <summary>What happened.</summary>
        public AgencyUserRoleAssignmentStatus Status { get; }

        /// <summary>Employee id when known.</summary>
        public int UserId { get; }

        /// <summary>Role id after the operation when a mapping remains.</summary>
        public int RoleId { get; }

        /// <summary>Role name after the operation when a mapping remains.</summary>
        public string? RoleName { get; }

        /// <summary>Current mapping token when a mapping remains.</summary>
        public byte[] RowVersion { get; }

        /// <summary>Optional detail for a rejected or failed operation.</summary>
        public string? Message { get; }

        /// <summary>True when the mapping was written or already matched the request.</summary>
        public bool Succeeded =>
            Status is AgencyUserRoleAssignmentStatus.Assigned
                or AgencyUserRoleAssignmentStatus.Reassigned
                or AgencyUserRoleAssignmentStatus.Removed
                or AgencyUserRoleAssignmentStatus.Unchanged;
    }
}
