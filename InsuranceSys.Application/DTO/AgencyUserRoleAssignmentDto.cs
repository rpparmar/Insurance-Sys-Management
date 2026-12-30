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

        /// <summary>Original override collection revision when a mapping already exists.</summary>
        public long? OriginalOverrideRevision { get; set; }

        /// <summary>True when reassignment or removal should delete every stored override. This is the default.</summary>
        public bool ClearOverrides { get; set; } = true;

        /// <summary>Canonical codes of overrides to keep when ClearOverrides is false.</summary>
        public IReadOnlyList<string>? RetainedOverrideCodes { get; set; }
    }
}
