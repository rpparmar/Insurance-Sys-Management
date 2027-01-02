namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of resolving one employee's permissions. A missing employee is distinct from an unassigned employee.
    /// </summary>
    public sealed class EmployeePermissionResolutionResult
    {
        /// <summary>True when the requested id is a live Agent sub user of the current agency.</summary>
        public bool EmployeeFound { get; init; }

        /// <summary>Resolved permissions when the employee was found.</summary>
        public EmployeeEffectivePermissions? Permissions { get; init; }

        /// <summary>Creates a not-found result that does not reveal another agency's employee.</summary>
        public static EmployeePermissionResolutionResult NotFound() => new() { EmployeeFound = false };

        /// <summary>Creates a successful lookup result.</summary>
        public static EmployeePermissionResolutionResult Found(EmployeeEffectivePermissions permissions) =>
            new() { EmployeeFound = true, Permissions = permissions };
    }
}
