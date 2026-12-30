namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Values the application accepts when saving role permission grants.
    /// Administrator identity comes from the signed-in claims, not from this contract.
    /// </summary>
    public sealed class SaveAgencyRolePermissionsDto
    {
        /// <summary>Role whose grants are being replaced with the submitted selection.</summary>
        public int RoleId { get; set; }

        /// <summary>Original role rowversion from the permission matrix.</summary>
        public byte[]? RowVersion { get; set; }

        /// <summary>Submitted permission codes. Null means the collection was missing.</summary>
        public IReadOnlyList<string>? SelectedPermissionCodes { get; set; }

        /// <summary>True when the administrator confirmed removal of every current grant.</summary>
        public bool ConfirmRemoveAll { get; set; }

        /// <summary>Catalogue fingerprint from the page that was opened.</summary>
        public string? CatalogVersion { get; set; }

        /// <summary>Authenticated AgencyUsers.UserId of the AgencyAdmin.</summary>
        public int ActorUserId { get; set; }
    }
}
