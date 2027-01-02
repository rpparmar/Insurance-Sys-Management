namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Active or retained agency role shown on the employee assignment dropdown.
    /// </summary>
    public sealed class AgencyRoleLookupDto
    {
        /// <summary>Tenant agency role id.</summary>
        public int RoleId { get; set; }

        /// <summary>Display name of the agency role.</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Whether the role is currently active.</summary>
        public bool IsActive { get; set; }
    }
}
