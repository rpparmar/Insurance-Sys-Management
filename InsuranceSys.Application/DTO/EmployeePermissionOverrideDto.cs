using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// One stored employee permission override.
    /// </summary>
    public sealed class EmployeePermissionOverrideDto
    {
        /// <summary>Canonical catalogue permission code, or the stored obsolete code.</summary>
        public required string PermissionCode { get; init; }

        /// <summary>Allow or Deny. Inherit is never stored.</summary>
        public EmployeePermissionOverrideState State { get; init; }

        /// <summary>True when the stored code is no longer in the catalogue.</summary>
        public bool IsObsolete { get; init; }
    }
}
