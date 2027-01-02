namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Role details and granted permission codes used to populate the permission matrix.
    /// </summary>
    public sealed class AgencyRolePermissionDto
    {
        /// <summary>Selected agency role id.</summary>
        public int RoleId { get; init; }

        /// <summary>Selected role name.</summary>
        public string RoleName { get; init; } = string.Empty;

        /// <summary>Optional role description.</summary>
        public string? Description { get; init; }

        /// <summary>True when the role is active. Inactive roles can still be configured.</summary>
        public bool IsActive { get; init; }

        /// <summary>Current SQL Server rowversion of the role.</summary>
        public byte[] RowVersion { get; init; } = [];

        /// <summary>Canonical permission codes currently granted to the role, including obsolete codes.</summary>
        public IReadOnlyList<string> GrantedPermissionCodes { get; init; } = [];
    }
}
