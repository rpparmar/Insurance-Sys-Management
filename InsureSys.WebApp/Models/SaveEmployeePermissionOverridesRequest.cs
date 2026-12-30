namespace Insurancesys.web.Models
{
    /// <summary>
    /// Browser request that saves employee permission overrides.
    /// Agency, actor, status, and calculated results are not accepted from the client.
    /// </summary>
    public sealed class SaveEmployeePermissionOverridesRequest
    {
        /// <summary>Employee whose overrides are being saved.</summary>
        public int EmployeeUserId { get; set; }

        /// <summary>Assigned role id captured when the page was opened.</summary>
        public int RoleId { get; set; }

        /// <summary>Original assignment token as Base64.</summary>
        public string? AssignmentRowVersion { get; set; }

        /// <summary>Original role token as Base64.</summary>
        public string? RoleRowVersion { get; set; }

        /// <summary>Original override collection revision. Null means the browser omitted the value.</summary>
        public long? OverrideRevision { get; set; }

        /// <summary>Catalogue fingerprint from the opened page.</summary>
        public string? CatalogueVersion { get; set; }

        /// <summary>Complete intended explicit Allow and Deny set.</summary>
        public List<SaveEmployeePermissionOverrideItemRequest>? Overrides { get; set; }

        /// <summary>Recognized override codes stored when the page was opened.</summary>
        public List<string>? ExpectedOverrideCodes { get; set; }

        /// <summary>Recognized codes restored to Inherit.</summary>
        public List<string>? RestoredToInherit { get; set; }

        /// <summary>True when the administrator confirmed a complete reset.</summary>
        public bool ConfirmResetAll { get; set; }
    }

    /// <summary>
    /// One explicit override in a save snapshot.
    /// </summary>
    public sealed class SaveEmployeePermissionOverrideItemRequest
    {
        /// <summary>Submitted permission code.</summary>
        public string? PermissionCode { get; set; }

        /// <summary>Allow or Deny.</summary>
        public string? State { get; set; }
    }
}
