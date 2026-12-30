namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Request to assign, replace, or keep one employee role mapping in the current tenant.
    /// </summary>
    public sealed class AgencyUserRoleAssignmentDto
    {
        /// <summary>Master AgencyUsers.UserId of the employee.</summary>
        public int UserId { get; set; }

        /// <summary>Newly selected agency role. Required for assign and replace.</summary>
        public int RoleId { get; set; }

        /// <summary>Master AgencyUsers.UserId of the signed-in AgencyAdmin.</summary>
        public int ActorUserId { get; set; }

        /// <summary>Original mapping token when a mapping already exists.</summary>
        public byte[]? OriginalRowVersion { get; set; }

        /// <summary>True when the form originally showed an assignment.</summary>
        public bool OriginallyAssigned { get; set; }
    }
}
