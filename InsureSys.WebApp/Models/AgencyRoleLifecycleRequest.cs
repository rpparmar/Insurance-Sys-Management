namespace Insurancesys.web.Models
{
    /// <summary>
    /// Listing request that activates or deactivates one agency role.
    /// Audit fields and tenant identity are not accepted from the browser.
    /// </summary>
    public sealed class AgencyRoleSetActiveRequest
    {
        /// <summary>Role to update. Must be a positive tenant key.</summary>
        public int RoleId { get; set; }

        /// <summary>Intended active state. A missing value is rejected; it is not treated as inactive.</summary>
        public bool? IsActive { get; set; }

        /// <summary>Original SQL Server rowversion as the Base64 string from the listing row.</summary>
        public string? RowVersion { get; set; }
    }

    /// <summary>
    /// Listing request that soft-deletes one agency role.
    /// Audit fields and tenant identity are not accepted from the browser.
    /// </summary>
    public sealed class AgencyRoleDeleteRequest
    {
        /// <summary>Role to soft-delete. Must be a positive tenant key.</summary>
        public int RoleId { get; set; }

        /// <summary>Original SQL Server rowversion as the Base64 string from the listing row.</summary>
        public string? RowVersion { get; set; }
    }
}
