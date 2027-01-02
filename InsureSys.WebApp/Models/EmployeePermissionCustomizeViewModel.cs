namespace Insurancesys.web.Models
{
    /// <summary>
    /// Employee permission customization page. Counts are calculated for the request and are not stored.
    /// </summary>
    public sealed class EmployeePermissionCustomizeViewModel
    {
        /// <summary>Master AgencyUsers.UserId.</summary>
        public int EmployeeUserId { get; init; }

        /// <summary>Employee display name.</summary>
        public string EmployeeDisplayName { get; init; } = string.Empty;

        /// <summary>Login username.</summary>
        public string Username { get; init; } = string.Empty;

        /// <summary>True when the employee account is active.</summary>
        public bool EmployeeIsActive { get; init; }

        /// <summary>Assigned role id.</summary>
        public int AssignedRoleId { get; init; }

        /// <summary>Assigned role name.</summary>
        public string AssignedRoleName { get; init; } = string.Empty;

        /// <summary>True when the assigned role exists and is active.</summary>
        public bool AssignedRoleIsActive { get; init; }

        /// <summary>True when three-state editing is allowed.</summary>
        public bool CanEdit { get; init; }

        /// <summary>True when a confirmed complete reset is allowed.</summary>
        public bool CanReset { get; init; }

        /// <summary>Assignment token as Base64.</summary>
        public string AssignmentRowVersion { get; init; } = string.Empty;

        /// <summary>Role token as Base64.</summary>
        public string RoleRowVersion { get; init; } = string.Empty;

        /// <summary>Override collection revision.</summary>
        public long OverrideRevision { get; init; }

        /// <summary>Catalogue fingerprint.</summary>
        public string CatalogueVersion { get; init; } = string.Empty;

        /// <summary>Recognized stored override codes.</summary>
        public IReadOnlyList<string> OriginalOverrideCodes { get; init; } = [];

        /// <summary>Obsolete stored override codes disclosed separately.</summary>
        public IReadOnlyList<string> ObsoleteOverrideCodes { get; init; } = [];

        /// <summary>Administrative warnings.</summary>
        public IReadOnlyList<string> ConfigurationWarnings { get; init; } = [];

        /// <summary>Number of registered permissions.</summary>
        public int TotalPermissions { get; init; }

        /// <summary>Number of inherited permissions.</summary>
        public int InheritedCount { get; init; }

        /// <summary>Number of explicit Allow overrides.</summary>
        public int ExplicitAllowCount { get; init; }

        /// <summary>Number of explicit Deny overrides.</summary>
        public int ExplicitDenyCount { get; init; }

        /// <summary>Number of effective permissions.</summary>
        public int EffectivePermissionCount { get; init; }

        /// <summary>Modules and permissions rendered from the catalogue.</summary>
        public IReadOnlyList<EmployeePermissionCustomizeModuleViewModel> Modules { get; init; } = [];

        /// <summary>Dependency graph and permission metadata for client-side recalculation.</summary>
        public string DependencyMetadataJson { get; init; } = "{}";

        /// <summary>True when authoritative information could not be retrieved.</summary>
        public bool RetrievalFailed { get; init; }

        /// <summary>Safe error text shown when retrieval fails.</summary>
        public string? RetrievalFailureMessage { get; init; }
    }

    /// <summary>
    /// One catalogue module on the customization page.
    /// </summary>
    public sealed class EmployeePermissionCustomizeModuleViewModel
    {
        /// <summary>Module key.</summary>
        public required string ModuleKey { get; init; }

        /// <summary>Module display name.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Permissions in catalogue order.</summary>
        public required IReadOnlyList<EmployeePermissionCustomizeItemViewModel> Permissions { get; init; }
    }

    /// <summary>
    /// One permission row on the customization page.
    /// </summary>
    public sealed class EmployeePermissionCustomizeItemViewModel
    {
        /// <summary>Canonical permission code.</summary>
        public required string Code { get; init; }

        /// <summary>Display name.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Catalogue description.</summary>
        public required string Description { get; init; }

        /// <summary>Owning module key.</summary>
        public required string ModuleKey { get; init; }

        /// <summary>Owning module display name.</summary>
        public required string ModuleName { get; init; }

        /// <summary>True when the assigned role grants the permission.</summary>
        public bool IsGrantedByRole { get; init; }

        /// <summary>Current override state name.</summary>
        public required string OverrideState { get; init; }

        /// <summary>True when the permission is currently effective.</summary>
        public bool IsEffective { get; init; }

        /// <summary>Calculated source label.</summary>
        public required string PermissionSource { get; init; }

        /// <summary>Human-readable reason.</summary>
        public required string Explanation { get; init; }

        /// <summary>True when the configured grant or Allow is unavailable.</summary>
        public bool IsUnavailable { get; init; }
    }
}
