namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Current tenant assignment for one employee, including the assigned role name and status.
    /// </summary>
    public sealed class AgencyUserRoleDto
    {
        /// <summary>Master AgencyUsers.UserId.</summary>
        public int UserId { get; set; }

        /// <summary>Assigned agency role id.</summary>
        public int RoleId { get; set; }

        /// <summary>Assigned agency role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Whether the assigned role is currently active.</summary>
        public bool RoleIsActive { get; set; }

        /// <summary>Whether the assigned role is soft-deleted.</summary>
        public bool RoleIsDeleted { get; set; }

        /// <summary>True when the mapping exists but the role row is missing.</summary>
        public bool RoleIsMissing { get; set; }

        /// <summary>Concurrency token for the current mapping.</summary>
        public byte[] RowVersion { get; set; } = [];

        /// <summary>Override collection revision. Zero when no override change has been saved.</summary>
        public long OverrideRevision { get; set; }

        /// <summary>Current SQL Server rowversion of the assigned role, when the role row exists.</summary>
        public byte[] RoleRowVersion { get; set; } = [];
    }
}
