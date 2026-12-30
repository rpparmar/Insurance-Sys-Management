namespace Insurancesys.web.Models
{
    /// <summary>
    /// Browser request that saves permission grants for one agency role.
    /// Agency, administrator, and audit fields are not accepted from the client.
    /// </summary>
    public sealed class SaveRolePermissionsRequest
    {
        /// <summary>Role whose grants are being saved.</summary>
        public int RoleId { get; set; }

        /// <summary>Original SQL Server rowversion as the Base64 string from the permission page.</summary>
        public string? RowVersion { get; set; }

        /// <summary>Selected permission codes. A missing collection is rejected.</summary>
        public List<string>? SelectedPermissionCodes { get; set; }

        /// <summary>True when the administrator confirmed removal of every current grant.</summary>
        public bool ConfirmRemoveAll { get; set; }

        /// <summary>Catalogue fingerprint rendered on the permission page.</summary>
        public string? CatalogVersion { get; set; }
    }
}
