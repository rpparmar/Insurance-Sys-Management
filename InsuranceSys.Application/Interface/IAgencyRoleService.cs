using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Tenant contract for agency-defined role listing, lookup, uniqueness, create, update, status, and soft delete.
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

        /// <summary>
        /// Sets IsActive on a non-deleted role when the submitted RowVersion matches. Name and description stay unchanged.
        /// </summary>
        Task<AgencyRoleSaveResult> SetRoleActiveAsync(int roleId, bool isActive, byte[] rowVersion, int actorUserId);

        /// <summary>
        /// Soft-deletes a non-deleted role when the submitted RowVersion matches. The historical row is retained.
        /// </summary>
        Task<AgencyRoleSaveResult> SoftDeleteRoleAsync(int roleId, byte[] rowVersion, int actorUserId);
        #endregion
    }
}
