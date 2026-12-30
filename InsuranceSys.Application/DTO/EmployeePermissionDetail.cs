using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Resolution detail for one catalogue permission. Display metadata stays in PermissionCatalog.
    /// </summary>
    public sealed class EmployeePermissionDetail
    {
        /// <summary>Canonical catalogue permission code.</summary>
        public required string PermissionCode { get; init; }

        /// <summary>True when the assigned role stores a recognized grant for this permission.</summary>
        public bool IsGrantedByRole { get; init; }

        /// <summary>Inherit, Allow, or Deny for this employee.</summary>
        public EmployeePermissionOverrideState OverrideState { get; init; }

        /// <summary>True when the employee currently has this permission.</summary>
        public bool IsEffective { get; init; }

        /// <summary>Granted, not granted, or configured but unavailable.</summary>
        public EmployeePermissionAvailability Availability { get; init; }

        /// <summary>Calculated source of the current result.</summary>
        public EmployeePermissionSource Source { get; init; }

        /// <summary>Human-readable source of the grant, or None.</summary>
        public string PermissionSource { get; init; } = string.Empty;

        /// <summary>Human-readable explanation of why the permission is available or unavailable.</summary>
        public string Explanation { get; init; } = string.Empty;

        /// <summary>Missing prerequisite display names when a configured grant cannot become effective.</summary>
        public IReadOnlyList<string> MissingPrerequisites { get; init; } = [];
    }
}
