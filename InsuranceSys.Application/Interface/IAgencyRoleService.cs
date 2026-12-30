using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Tenant contract for agency-defined role listing, lookup, uniqueness, create, and update.
    /// </summary>
    public interface IAgencyRoleService
    {
        #region Contract
        /// <summary>
        /// Returns the paged agency role grid. The first table is TotalRecords; the second is the page.
        /// </summary>
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);

        /// <summary>
        /// Returns a non-deleted role from the current tenant, including inactive roles, or null.
        /// </summary>
        Task<AgencyRoleEntity?> GetByIdAsync(int roleId);

        /// <summary>
        /// True when no other non-deleted role in this tenant uses the trimmed name, ignoring case.
        /// </summary>
        Task<bool> IsRoleNameAvailableAsync(string roleName, int? excludeRoleId = null);

        /// <summary>
        /// Creates an active, non-deleted role and stamps creation audit from the actor.
        /// </summary>
        Task<AgencyRoleSaveResult> CreateAsync(AgencyRoleUpsertDto dto);

        /// <summary>
        /// Updates RoleName and Description of a non-deleted role when the submitted RowVersion matches.
        /// </summary>
        Task<AgencyRoleSaveResult> UpdateAsync(AgencyRoleUpsertDto dto);
        #endregion
    }
}
