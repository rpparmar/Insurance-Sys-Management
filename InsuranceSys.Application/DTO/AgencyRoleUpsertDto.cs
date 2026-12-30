namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Values the application accepts when creating or updating an agency role.
    /// Audit, status, and delete flags are applied by the repository, not by this contract.
    /// </summary>
    public sealed class AgencyRoleUpsertDto
    {
        /// <summary>Existing role key. Zero means create.</summary>
        public int RoleId { get; set; }

        /// <summary>Trimmed role name.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Trimmed description, or null when the submitted text is empty.</summary>
        public string? Description { get; set; }

        /// <summary>Original rowversion supplied by the edit form. Unused on create.</summary>
        public byte[]? RowVersion { get; set; }

        /// <summary>Authenticated AgencyUsers.UserId of the caller.</summary>
        public int ActorUserId { get; set; }
    }
}
