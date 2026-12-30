using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Loads, saves, and resets employee permission overrides after Master eligibility checks.
    /// </summary>
    public interface IEmployeePermissionOverrideService
    {
        #region Contract
        /// <summary>
        /// Loads the current override configuration for one employee of the signed-in agency.
        /// </summary>
        Task<EmployeePermissionConfigurationDto?> GetEmployeeOverridesAsync(
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates and saves the complete intended override snapshot.
        /// </summary>
        Task<EmployeePermissionOverrideResult> SaveEmployeeOverridesAsync(
            int agencyId,
            int actorUserId,
            SaveEmployeePermissionOverridesDto dto,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes every stored override after an explicit reset confirmation.
        /// </summary>
        Task<EmployeePermissionOverrideResult> ResetEmployeeOverridesAsync(
            int agencyId,
            int actorUserId,
            SaveEmployeePermissionOverridesDto dto,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Counts stored overrides for one employee.
        /// </summary>
        Task<int> CountOverridesAsync(int userId);
        #endregion
    }
}
