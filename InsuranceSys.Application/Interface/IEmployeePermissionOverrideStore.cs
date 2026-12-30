using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Tenant persistence for employee permission overrides.
    /// </summary>
    public interface IEmployeePermissionOverrideStore
    {
        #region Contract
        /// <summary>
        /// Loads stored overrides for one employee in one query.
        /// </summary>
        Task<IReadOnlyList<EmployeePermissionOverrideDto>> GetOverridesAsync(int userId);

        /// <summary>
        /// Counts stored overrides for the supplied employees in one grouped query.
        /// </summary>
        Task<IReadOnlyDictionary<int, int>> GetOverrideCountsByUserIdsAsync(IReadOnlyCollection<int> userIds);

        /// <summary>
        /// Persists a validated differential override change for one employee.
        /// </summary>
        Task<EmployeePermissionOverrideResult> SaveOverridesAsync(
            SaveEmployeePermissionOverridesDto dto,
            IReadOnlyDictionary<string, bool> intendedOverrides,
            IReadOnlyCollection<string> obsoleteCodesToPreserve);

        /// <summary>
        /// Removes every stored override for one employee after a confirmed reset.
        /// </summary>
        Task<EmployeePermissionOverrideResult> ResetOverridesAsync(SaveEmployeePermissionOverridesDto dto);
        #endregion
    }
}
