namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of creating or updating an agency role.
    /// </summary>
    public enum AgencyRoleSaveStatus
    {
        /// <summary>The role was created or updated.</summary>
        Success = 0,

        /// <summary>Another non-deleted role in this tenant already uses the name.</summary>
        DuplicateName = 1,

        /// <summary>The role id does not match a non-deleted role in this tenant.</summary>
        NotFound = 2,

        /// <summary>The submitted RowVersion does not match the stored row.</summary>
        ConcurrencyConflict = 3,

        /// <summary>The request is missing a required identifier, actor, or concurrency token.</summary>
        InvalidRequest = 4,

        /// <summary>The role exists in this tenant but is already soft-deleted.</summary>
        AlreadyDeleted = 5,

        /// <summary>Activation was requested for a role that is already active.</summary>
        AlreadyActive = 6,

        /// <summary>Deactivation was requested for a role that is already inactive.</summary>
        AlreadyInactive = 7
    }

    /// <summary>
    /// Result of an agency role create or update.
    /// </summary>
    public sealed class AgencyRoleSaveResult
    {
        /// <summary>Creates a result for the given status.</summary>
        public AgencyRoleSaveResult(AgencyRoleSaveStatus status, int roleId = 0)
        {
            Status = status;
            RoleId = roleId;
        }

        /// <summary>What happened.</summary>
        public AgencyRoleSaveStatus Status { get; }

        /// <summary>Saved role id when the operation succeeded.</summary>
        public int RoleId { get; }

        /// <summary>True when the role was created or updated.</summary>
        public bool Succeeded => Status == AgencyRoleSaveStatus.Success;
    }
}
