using InsuranceSys.Domain.Entities;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application
{
    public interface IStateService
    {
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);
        Task<StateEntity?> GetByIdAsync(int stateID);
        Task<int> AddAsync(StateEntity model);
        Task<int> UpdateAsync(StateEntity model);
        Task<int> DeleteAsync(int stateID);
        Task<int> UpdateStatusAsync(int stateID, bool status);
        Task<bool> FindByNameAsync(int countryID, string stateName, int? excludeId = null);
        Task<bool> FindByCodeAsync(int countryID, string stateCode, int? excludeId = null);

        /// <summary>
        /// The smallest StateID for an active state with this code in the country, or null.
        /// The code comparison ignores case.
        /// </summary>
        Task<int?> FindActiveByCodeAsync(int countryId, string stateCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Active states in this tenant, ordered by name, for the import template.
        /// </summary>
        Task<List<StateEntity>> ListActiveAsync(CancellationToken cancellationToken = default);

        Task<List<StateEntity>> GetByCountryAsync(int countryID);
    }
}
