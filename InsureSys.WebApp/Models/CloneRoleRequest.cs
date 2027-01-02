namespace Insurancesys.web.Models
{
    /// <summary>
    /// Browser request that creates a new agency role from an existing role.
    /// Agency, administrator, status, and audit fields are not accepted from the client.
    /// </summary>
    public sealed class CloneRoleRequest
    {
        /// <summary>Existing role used as the one-time starting configuration.</summary>
        public int SourceRoleId { get; set; }

        /// <summary>Original source role rowversion as the Base64 string from the Clone Role page.</summary>
        public string? SourceRoleRowVersion { get; set; }

        /// <summary>Name for the new role.</summary>
        public string? NewRoleName { get; set; }

        /// <summary>Optional description for the new role.</summary>
        public string? Description { get; set; }

        /// <summary>Selected permission codes. A missing collection is rejected.</summary>
        public List<string>? SelectedPermissionCodes { get; set; }

        /// <summary>True when the administrator confirmed creating the new role with no permissions.</summary>
        public bool ConfirmCreateWithoutPermissions { get; set; }

        /// <summary>Catalogue fingerprint rendered on the Clone Role page.</summary>
        public string? CatalogVersion { get; set; }
    }
}
