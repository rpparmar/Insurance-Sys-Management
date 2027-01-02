using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Read contract for agency-defined role listing in the current tenant database.
    /// </summary>
    public interface IAgencyRoleService
    {
        #region Contract
        /// <summary>
        /// Returns the paged agency role grid. The first table is TotalRecords; the second is the page.
        /// </summary>
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);
        #endregion
    }
}
