using InsuranceSys.Domain.Entities;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application
{
    public interface ICountryService
    {
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);
        Task<CountryEntity?> GetByIdAsync(int countryID);
        Task<int> AddAsync(CountryEntity model);
        Task<int> UpdateAsync(CountryEntity model);
        Task<int> DeleteAsync(int countryID);
        Task<int> UpdateStatusAsync(int countryID, bool status);
        Task<bool> FindByNameAsync(string countryName, int? excludeId = null);
        Task<bool> FindByCodeAsync(string countryCode, int? excludeId = null);

        /// <summary>
        /// The smallest CountryID for an active country with this code, or null.
        /// The code comparison ignores case.
        /// </summary>
        Task<int?> FindActiveByCodeAsync(string countryCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Active countries in this tenant, ordered by name, for the import template.
        /// </summary>
        Task<List<CountryEntity>> ListActiveAsync(CancellationToken cancellationToken = default);
    }
}
