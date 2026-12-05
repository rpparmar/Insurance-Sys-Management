using InsuranceSys.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Application.Interface
{
    public interface IInsuranceTypeService
    {
        Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections);
        Task<InsuranceTypeEntity?> GetByIdAsync(int CompanyID);
        /// <summary>Inserts the insurance type and its company mappings, storing <paramref name="agencyId"/> on each new row.</summary>
        Task<int> AddAsync(InsuranceTypeEntity model, int? agencyId);

        /// <summary>
        /// Updates the insurance type. AgencyID on the type is preserved.
        /// A mapping inserted by this update stores <paramref name="agencyId"/>.
        /// </summary>
        Task<int> UpdateAsync(InsuranceTypeEntity model, int? agencyId);
        Task<int> DeleteAsync(int InsuranceTypeId);
        Task<int> UpdateStatusAsync(int InsuranceTypeId, bool status);
        Task<bool> FindByNameAsync(string InsuranceType);
        Task<IReadOnlyList<InsuranceTypeEntity>> GetAllNonDeletedAsync();
        Task<HashSet<int>> GetActiveInsuranceTypeIdsAsync();
    }
}
