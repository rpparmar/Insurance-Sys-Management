namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of creating a new agency role from an existing role.
    /// </summary>
    public enum CloneAgencyRoleStatus
    {
        /// <summary>The new role and its permission grants were committed together.</summary>
        Success = 0,

        /// <summary>Another non-deleted role in this tenant already uses the name.</summary>
        DuplicateName = 1,

        /// <summary>The new role name is empty, whitespace, or longer than the stored limit.</summary>
        InvalidRoleName = 2,

        /// <summary>The source role is missing, deleted, or otherwise not eligible for cloning.</summary>
        InvalidSourceRole = 3,

        /// <summary>The submitted permission codes failed catalogue validation.</summary>
        InvalidPermissionSelection = 4,

        /// <summary>The submitted selection is missing one or more catalogue prerequisites.</summary>
        DependencyViolation = 5,

        /// <summary>The source role rowversion no longer matches the stored role.</summary>
        ConcurrencyConflict = 6,

        /// <summary>The page was opened against a different permission catalogue.</summary>
        CatalogChanged = 7,

        /// <summary>The request is missing a required identifier, token, collection, or confirmation.</summary>
        InvalidRequest = 8,

        /// <summary>The tenant write failed and the transaction was rolled back.</summary>
        PersistenceFailure = 9
    }

    /// <summary>
    /// Result of cloning an agency role, including the new role id and granted permission count.
    /// </summary>
    public sealed class CloneAgencyRoleResult
    {
        /// <summary>Creates a result for the given status.</summary>
        public CloneAgencyRoleResult(
            CloneAgencyRoleStatus status,
            int roleId = 0,
            int grantedPermissionCount = 0,
            string? message = null)
        {
            Status = status;
            RoleId = roleId;
            GrantedPermissionCount = grantedPermissionCount;
            Message = message;
        }

        /// <summary>What happened.</summary>
        public CloneAgencyRoleStatus Status { get; }

        /// <summary>Newly created role id when the clone succeeded.</summary>
        public int RoleId { get; }

        /// <summary>Number of permissions granted to the new role.</summary>
        public int GrantedPermissionCount { get; }

        /// <summary>Actionable rejection text when the clone did not succeed.</summary>
        public string? Message { get; }

        /// <summary>True when the new role and its grants were committed.</summary>
        public bool Succeeded => Status == CloneAgencyRoleStatus.Success;
    }
}
