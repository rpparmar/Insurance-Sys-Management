using AutoMapper;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel.Design;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Infrastructure.Repositories
{
    public class InsuranceTypeRepository : SharedEFdbContextRepositoryBase, IInsuranceTypeService
    {
        private readonly IAdoNetDBContext _dbcontext;
        private readonly IMapper _mapper;
        public InsuranceTypeRepository(
            IEFdbContextProvider contextProvider, IAdoNetDBContext dbcontext
            , IMapper mapper) : base(contextProvider)
        {
            _dbcontext = dbcontext;
            _mapper = mapper;
        }
        public async Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections)
        {
            return await _dbcontext.GetDataSetAsync(paramCollections, CommandType.StoredProcedure, "InsuranceTypeMaster_GetAll");
        }
        public async Task<InsuranceTypeEntity?> GetByIdAsync(int InsuranceTypeId, int? agencyId = null, bool includeAssociations = true)
        {
            #region Old
            //using var _efdbcontext = await CreateContextAsync();

            //// Fetch Insurance Type
            //var insuranceType = await _efdbcontext.EFInsuranceTypes
            //                .FirstOrDefaultAsync(c => c.InsuranceTypeId == InsuranceTypeId);
            //if (insuranceType == null)
            //    return null;
            //// Fetch associated company IDs
            //var companyIds = await _efdbcontext.EFMappingCompanyInsuranceType
            //    .Where(m => m.InsuranceTypeId == InsuranceTypeId && m.IsActive == true)
            //    .Select(m => m.CompanyID.ToString())
            //    .ToListAsync();
            //// Join them into comma-separated string
            //insuranceType.AssociationWithCompanyIDs = string.Join(",", companyIds);
            //return insuranceType; 
            #endregion

            return await ExecuteReadAsync(async context =>
            {
                // Fetch Insurance Type
                var insuranceType = await context.EFInsuranceTypes
                    .AsNoTracking()  // ÃƒÆ’Ã‚Â¢Ãƒâ€¦Ã¢â‚¬Å“ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ Read-only operation
                    .FirstOrDefaultAsync(c => c.InsuranceTypeId == InsuranceTypeId
                        && (!agencyId.HasValue || (!c.IsDeleted
                            && (c.AgencyID == null || c.AgencyID <= 0 || c.AgencyID == agencyId))));

                if (insuranceType == null || !includeAssociations)
                    return null;

                // Fetch associated company IDs
                var companyIds = await context.EFMappingCompanyInsuranceType
                    .AsNoTracking()  // ÃƒÆ’Ã‚Â¢Ãƒâ€¦Ã¢â‚¬Å“ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â¦ Read-only operation
                    .Where(m => m.InsuranceTypeId == InsuranceTypeId && m.IsActive
                        && (!agencyId.HasValue || m.AgencyID == null || m.AgencyID <= 0 || m.AgencyID == agencyId))
                    .Select(m => m.CompanyID.ToString())
                    .ToListAsync();

                // Join them into comma-separated string
                insuranceType.AssociationWithCompanyIDs = string.Join(",", companyIds);

                return insuranceType;
            });
        }
        public async Task<int> AddAsync(InsuranceTypeEntity insuranceType)
        {
            #region Old
            //using var _efdbcontext = await CreateContextAsync();
            //insuranceType.CreatedOn = DateTime.UtcNow;
            //insuranceType.UpdatedOn = DateTime.UtcNow;
            //await _efdbcontext.EFInsuranceTypes.AddAsync(insuranceType);
            //var result = await _efdbcontext.SaveChangesAsync();
            //if (result > 0 && !string.IsNullOrWhiteSpace(insuranceType.AssociationWithCompanyIDs))
            //{
            //    // Use the auto-generated primary key (InsuranceTypeId)
            //    int newInsuranceTypeId = insuranceType.InsuranceTypeId;

            //    // Split and map company IDs
            //    var companyMappings = insuranceType.AssociationWithCompanyIDs
            //        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            //        .Select(id => int.TryParse(id, out var companyId) ? new Mapping_Company_InsuranceType
            //        {
            //            CompanyID = companyId,
            //            InsuranceTypeId = newInsuranceTypeId,
            //            CreatedOn = DateTime.UtcNow,
            //            UpdatedOn = DateTime.UtcNow,
            //            IsActive = true
            //        } : null)
            //        .Where(mapping => mapping != null)
            //        .ToList();

            //    // Add all mappings in one go
            //    if (companyMappings.Any())
            //    {
            //        await _efdbcontext.EFMappingCompanyInsuranceType.AddRangeAsync(companyMappings);
            //        await _efdbcontext.SaveChangesAsync();
            //    }
            //}
            //return result; 
            #endregion

            return await ExecuteWriteAsync(async context =>
            {
                insuranceType.CreatedOn = DateTime.UtcNow;
                insuranceType.UpdatedOn = DateTime.UtcNow;

                await context.EFInsuranceTypes.AddAsync(insuranceType);
                var result = await context.SaveChangesAsync();

                if (result > 0 && !string.IsNullOrWhiteSpace(insuranceType.AssociationWithCompanyIDs))
                {
                    // Use the auto-generated primary key (InsuranceTypeId)
                    int newInsuranceTypeId = insuranceType.InsuranceTypeId;

                    // Split and map company IDs
                    var companyMappings = new List<Mapping_Company_InsuranceType>();
                    foreach (var id in insuranceType.AssociationWithCompanyIDs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (!int.TryParse(id, out var companyId))
                            continue;

                        companyMappings.Add(new Mapping_Company_InsuranceType
                        {
                            CompanyID = companyId,
                            InsuranceTypeId = newInsuranceTypeId,
                            CreatedOn = DateTime.UtcNow,
                            UpdatedOn = DateTime.UtcNow,
                            IsActive = true,
                            AgencyID = insuranceType.AgencyID
                        });
                    }

                    // Add all mappings in one go
                    if (companyMappings.Any())
                    {
                        await context.EFMappingCompanyInsuranceType.AddRangeAsync(companyMappings);
                        await context.SaveChangesAsync();
                    }
                }

                return result;
            });
        }
        /// <summary>
        /// Updates the insurance type. The stored AgencyID is kept and copied onto each new mapping row.
        /// </summary>
        public async Task<int> UpdateAsync(InsuranceTypeEntity insuranceType, int? agencyId = null)
        {
            #region Old
            //using var _efdbcontext = await CreateContextAsync();
            //// Fetch current mappings from the DB
            //var existingMappings = await _efdbcontext.EFMappingCompanyInsuranceType
            //    .Where(m => m.InsuranceTypeId == insuranceType.InsuranceTypeId)
            //    .ToListAsync();

            //// Parse the new set of company IDs from AssociationWithCompanyIDs
            //var newCompanyIds = insuranceType.AssociationWithCompanyIDs?
            //    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            //    .Select(id => int.TryParse(id, out var cid) ? cid : (int?)null)
            //    .Where(cid => cid.HasValue)
            //    .Select(cid => cid.Value)
            //    .ToHashSet() ?? new HashSet<int>();

            //var now = DateTime.UtcNow;

            //// Handle existing mappings
            //foreach (var mapping in existingMappings)
            //{
            //    if (newCompanyIds.Contains(mapping.CompanyID))
            //    {
            //        if (!mapping.IsActive)
            //        {
            //            // Reactivate if it was inactive
            //            mapping.IsActive = true;
            //            mapping.UpdatedOn = now;
            //        }

            //        // Remove from the newCompanyIds to avoid re-adding it below
            //        newCompanyIds.Remove(mapping.CompanyID);
            //    }
            //    else
            //    {
            //        // Mark as inactive if it exists in DB but not in the new list
            //        if (mapping.IsActive)
            //        {
            //            mapping.IsActive = false;
            //            mapping.UpdatedOn = now;
            //        }
            //    }
            //}
            //// Add fresh new mappings
            //var newMappings = newCompanyIds.Select(cid => new Mapping_Company_InsuranceType
            //{
            //    CompanyID = cid,
            //    InsuranceTypeId = insuranceType.InsuranceTypeId,
            //    IsActive = true,
            //    CreatedOn = now,
            //    UpdatedOn = now
            //}).ToList();
            //if (newMappings.Any())
            //    await _efdbcontext.EFMappingCompanyInsuranceType.AddRangeAsync(newMappings);

            //insuranceType.UpdatedOn = now;
            //_efdbcontext.EFInsuranceTypes.Update(insuranceType);
            //return await _efdbcontext.SaveChangesAsync(); 
            #endregion

            return await ExecuteWriteAsync(async context =>
            {
                var storedType = await context.EFInsuranceTypes.FirstOrDefaultAsync(type =>
                    type.InsuranceTypeId == insuranceType.InsuranceTypeId && !type.IsDeleted
                    && type.AgencyID == insuranceType.AgencyID);
                if (storedType is null)
                    return 0;

                // Update the master and mappings together in the existing SaveChanges transaction.
                var existingMappings = await context.EFMappingCompanyInsuranceType
                    .Where(m => m.InsuranceTypeId == insuranceType.InsuranceTypeId
                        && (!agencyId.HasValue || m.AgencyID == null || m.AgencyID <= 0 || m.AgencyID == agencyId))
                    .ToListAsync();

                // Parse the new set of company IDs from AssociationWithCompanyIDs
                var newCompanyIds = new HashSet<int>();
                if (insuranceType.AssociationWithCompanyIDs is not null)
                {
                    foreach (var id in insuranceType.AssociationWithCompanyIDs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (int.TryParse(id, out var cid))
                            newCompanyIds.Add(cid);
                    }
                }

                var now = DateTime.UtcNow;

                // Handle existing mappings
                foreach (var mapping in existingMappings)
                {
                    if (newCompanyIds.Contains(mapping.CompanyID))
                    {
                        if (!mapping.IsActive)
                        {
                            // Reactivate if it was inactive
                            mapping.IsActive = true;
                            mapping.UpdatedOn = now;
                        }
                        // Remove from the newCompanyIds to avoid re-adding it below
                        newCompanyIds.Remove(mapping.CompanyID);
                    }
                    else
                    {
                        // Mark as inactive if it exists in DB but not in the new list
                        if (mapping.IsActive)
                        {
                            mapping.IsActive = false;
                            mapping.UpdatedOn = now;
                        }
                    }
                }

                // Add fresh new mappings
                var newMappings = newCompanyIds.Select(cid => new Mapping_Company_InsuranceType
                {
                    CompanyID = cid,
                    InsuranceTypeId = insuranceType.InsuranceTypeId,
                    IsActive = true,
                    CreatedOn = now,
                    UpdatedOn = now,
                    AgencyID = storedType.AgencyID
                }).ToList();

                if (newMappings.Any())
                    await context.EFMappingCompanyInsuranceType.AddRangeAsync(newMappings);

                storedType.InsuranceType = insuranceType.InsuranceType;
                storedType.InsuranceTypeCode = insuranceType.InsuranceTypeCode;
                storedType.IconClass = insuranceType.IconClass;
                storedType.IsActive = insuranceType.IsActive;
                storedType.UpdatedOn = now;

                return await context.SaveChangesAsync();
            });
        }
        public async Task<int> DeleteAsync(int InsuranceTypeId)
        {
            #region Old
            //using var _efdbcontext = await CreateContextAsync();
            //var _insuranceType = await _efdbcontext.EFInsuranceTypes.FindAsync(InsuranceTypeId);
            //if (_insuranceType != null)
            //{
            //    _insuranceType.UpdatedOn = DateTime.UtcNow;
            //    _insuranceType.IsDeleted = true;
            //}
            //return await _efdbcontext.SaveChangesAsync(); 
            #endregion

            return await ExecuteWriteAsync(async context =>
            {
                var insuranceType = await context.EFInsuranceTypes.FindAsync(InsuranceTypeId);

                if (insuranceType != null)
                {
                    insuranceType.UpdatedOn = DateTime.UtcNow;
                    insuranceType.IsDeleted = true;
                }

                return await context.SaveChangesAsync();
            });
        }
        public async Task<int> UpdateStatusAsync(int InsuranceTypeId, bool status)
        {
            #region Old
            //using var _efdbcontext = await CreateContextAsync();
            //var _insuranceType = await _efdbcontext.EFInsuranceTypes.FindAsync(InsuranceTypeId);
            //if (_insuranceType != null)
            //{
            //    _insuranceType.UpdatedOn = DateTime.UtcNow;
            //    _insuranceType.IsActive = status;
            //}
            //return await _efdbcontext.SaveChangesAsync(); 
            #endregion

            return await ExecuteWriteAsync(async context =>
            {
                var insuranceType = await context.EFInsuranceTypes.FindAsync(InsuranceTypeId);

                if (insuranceType != null)
                {
                    insuranceType.UpdatedOn = DateTime.UtcNow;
                    insuranceType.IsActive = status;
                }

                return await context.SaveChangesAsync();
            });
        }
        public async Task<bool> FindByNameAsync(string InsuranceType, int? excludeId = null)
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFInsuranceTypes
                    .AsNoTracking()
                    .AnyAsync(c => c.InsuranceType == InsuranceType && !c.IsDeleted
                        && (!excludeId.HasValue || c.InsuranceTypeId != excludeId.Value));
            });
        }

        public async Task<IReadOnlyList<InsuranceTypeEntity>> GetAllNonDeletedAsync()
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFInsuranceTypes
                    .AsNoTracking()
                    .Where(c => !c.IsDeleted)
                    .OrderBy(c => c.InsuranceTypeId)
                    .ToListAsync();
            });
        }

        public async Task<HashSet<int>> GetActiveInsuranceTypeIdsAsync()
        {
            return await ExecuteReadAsync(async context =>
            {
                var ids = await context.EFInsuranceTypes
                    .AsNoTracking()
                    .Where(c => !c.IsDeleted && c.IsActive)
                    .Select(c => c.InsuranceTypeId)
                    .ToListAsync();
                return ids.ToHashSet();
            });
        }
    }
}
