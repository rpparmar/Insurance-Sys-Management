using InsuranceSys.Application;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository for agency-defined role listing through AgencyRole_GetAll.
    /// </summary>
    public class AgencyRoleRepository : SharedEFdbContextRepositoryBase, IAgencyRoleService
    {
        private readonly IAdoNetDBContext _dbcontext;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider and ADO.NET context.
        /// </summary>
        public AgencyRoleRepository(IEFdbContextProvider contextProvider, IAdoNetDBContext dbcontext) : base(contextProvider)
        {
            _dbcontext = dbcontext;
        }

        #region Public Methods
        /// <summary>
        /// Executes AgencyRole_GetAll against the current tenant database.
        /// </summary>
        public async Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections)
        {
            return await _dbcontext
                .GetDataSetAsync(paramCollections, CommandType.StoredProcedure, "AgencyRole_GetAll")
                .ConfigureAwait(false);
        }
        #endregion
    }
}
