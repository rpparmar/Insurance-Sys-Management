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

        /// <summary>Concurrency token for the current mapping.</summary>
        public byte[] RowVersion { get; set; } = [];
    }
}
