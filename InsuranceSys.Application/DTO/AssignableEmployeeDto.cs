namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Master employee membership used to validate a role assignment. Password fields are not included.
    /// </summary>
    public sealed class AssignableEmployeeDto
    {
        /// <summary>Master AgencyUsers.UserId.</summary>
        public int UserId { get; set; }

        /// <summary>Master agency that owns the employee.</summary>
        public int? AgencyId { get; set; }

        /// <summary>Platform role. Employees remain Agent.</summary>
        public int Role { get; set; }

        /// <summary>True when the account is a sub user.</summary>
        public bool IsSubUser { get; set; }

        /// <summary>Whether the employee can currently sign in.</summary>
        public bool IsActive { get; set; }

        /// <summary>Whether the employee is soft-deleted.</summary>
        public bool IsDeleted { get; set; }

        /// <summary>Login username used only for display in assignment messages.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Display name built from the stored name fields.</summary>
        public string DisplayName { get; set; } = string.Empty;
    }
}
