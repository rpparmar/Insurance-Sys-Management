using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Tenant contract for reading and saving agency role permission grants.
    /// </summary>
    public interface IAgencyRolePermissionService
    {
        #region Contract
        /// <summary>
        /// Loads a non-deleted role, its granted permission codes, and its current RowVersion.
        /// Inactive roles are included. Soft-deleted roles return null.
        /// </summary>
        Task<AgencyRolePermissionDto?> GetRolePermissionsAsync(int roleId);

        /// <summary>
        /// Validates the submitted selection and persists only the grant and revoke differences.
        /// </summary>
        Task<RolePermissionSaveResult> SaveRolePermissionsAsync(SaveAgencyRolePermissionsDto dto);
        #endregion
    }
}
