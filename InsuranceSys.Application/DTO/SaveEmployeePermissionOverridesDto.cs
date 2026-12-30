using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Complete intended override snapshot for one employee.
    /// </summary>
    public sealed class SaveEmployeePermissionOverridesDto
    {
        /// <summary>Master AgencyUsers.UserId of the employee.</summary>
        public int EmployeeUserId { get; set; }

        /// <summary>Assigned role id captured when the page was opened.</summary>
        public int RoleId { get; set; }

        /// <summary>Original assignment concurrency token.</summary>
        public byte[] AssignmentRowVersion { get; set; } = [];

        /// <summary>Original role concurrency token.</summary>
        public byte[] RoleRowVersion { get; set; } = [];

        /// <summary>Original override collection revision.</summary>
        public long OverrideRevision { get; set; }

        /// <summary>Catalogue fingerprint from the opened page.</summary>
        public string? CatalogueVersion { get; set; }

        /// <summary>Complete intended recognized explicit Allow and Deny set. Inherit is omitted.</summary>
        public IReadOnlyList<EmployeePermissionOverrideChangeDto>? Overrides { get; set; }

        /// <summary>Recognized override codes that were stored when the page was opened.</summary>
        public IReadOnlyList<string>? OriginalOverrideCodes { get; set; }

        /// <summary>Recognized codes restored to Inherit in this save.</summary>
        public IReadOnlyList<string>? RestoredToInherit { get; set; }

        /// <summary>True when the administrator confirmed removal of every stored override.</summary>
        public bool ConfirmResetAll { get; set; }

        /// <summary>Master AgencyUsers.UserId of the signed-in AgencyAdmin.</summary>
        public int ActorUserId { get; set; }
    }

    /// <summary>
    /// One intended explicit override in a save snapshot.
    /// </summary>
    public sealed class EmployeePermissionOverrideChangeDto
    {
        /// <summary>Submitted permission code.</summary>
        public string? PermissionCode { get; set; }

        /// <summary>Allow or Deny. Inherit is not posted in the explicit set.</summary>
        public EmployeePermissionOverrideState State { get; set; }
    }
}
