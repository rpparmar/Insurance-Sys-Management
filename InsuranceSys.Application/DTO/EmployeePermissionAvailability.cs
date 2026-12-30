namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Preview state of one catalogue permission for an employee.
    /// </summary>
    public enum EmployeePermissionAvailability
    {
        /// <summary>The permission is granted by the role and currently effective.</summary>
        Granted = 0,

        /// <summary>The assigned role does not grant the permission.</summary>
        NotGranted = 1,

        /// <summary>The role grants the permission, but eligibility or dependencies make it ineffective.</summary>
        Unavailable = 2
    }
}
