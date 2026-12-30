namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Values the application accepts when creating a new agency role from an existing role.
    /// Administrator identity, status, and audit fields come from the signed-in claims and repository, not from this contract.
    /// </summary>
    public sealed class CloneAgencyRoleDto
    {
        /// <summary>Existing role used as the one-time starting configuration.</summary>
        public int SourceRoleId { get; set; }

        /// <summary>Original source role rowversion captured when the Clone Role page was opened.</summary>
        public byte[]? SourceRoleRowVersion { get; set; }

        /// <summary>Trimmed name for the new role.</summary>
        public string NewRoleName { get; set; } = string.Empty;

        /// <summary>Trimmed description, or null when the submitted text is empty.</summary>
        public string? Description { get; set; }

        /// <summary>Submitted permission codes. Null means the collection was missing.</summary>
        public IReadOnlyList<string>? SelectedPermissionCodes { get; set; }

        /// <summary>True when the administrator confirmed creating the new role with no permissions.</summary>
        public bool ConfirmCreateWithoutPermissions { get; set; }

        /// <summary>Catalogue fingerprint from the page that was opened.</summary>
        public string? CatalogVersion { get; set; }

        /// <summary>Authenticated AgencyUsers.UserId of the AgencyAdmin.</summary>
        public int ActorUserId { get; set; }
    }
}
