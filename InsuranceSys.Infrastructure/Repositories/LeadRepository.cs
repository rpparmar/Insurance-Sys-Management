using AutoMapper;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using System.Collections.Immutable;
using System.ComponentModel.Design;
using System.Data;

namespace InsuranceSys.Infrastructure.Repositories
{
    public class LeadRepository : SharedEFdbContextRepositoryBase, ILeadService
    {
        private readonly IAdoNetDBContext _dbcontext;        
        public LeadRepository(
            IEFdbContextProvider contextProvider, IAdoNetDBContext dbcontext) : base(contextProvider)
        {
            _dbcontext = dbcontext;            
        }
        public async Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections)
        {
            return await _dbcontext.GetDataSetAsync(paramCollections, CommandType.StoredProcedure, "Lead_GetAll");
        }
        public async Task<LeadEntity?> GetByIdAsync(int LeadID)
        {
            return await ExecuteReadAsync(async context =>
            {
                // AsNoTracking for read operations (better performance)
                return await context.EFLeads
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.LeadID == LeadID);
            });
        }
        /// <summary>
        /// Inserts a lead. AssignedTo is the assignee and CreatedByUserId is the inserter, both already set on the entity.
        /// </summary>
        public async Task<int> AddAsync(LeadEntity lead)
        {            
            return await ExecuteWriteAsync(async context =>
            {
                lead.InquiryDate = DateTime.UtcNow;               
                await context.EFLeads.AddAsync(lead);
                return await context.SaveChangesAsync();
            });
        }
        /// <summary>
        /// Updates the lead. The caller sets AssignedTo to the mapped AgencyUsers.UserId before this write.
        /// CreatedByUserId, ConvertedCustomerID, and InquiryDate are read back from the stored row so a null on the incoming entity cannot clear them.
        /// A stored AgencyID is kept. A null stored AgencyID is filled from the signed-in agency on the incoming entity.
        /// </summary>
        public async Task<int> UpdateAsync(LeadEntity lead)
        {            
            return await ExecuteWriteAsync(async context =>
            {
                var stored = await context.EFLeads.AsNoTracking()
                    .Where(existing => existing.LeadID == lead.LeadID)
                    .Select(existing => new { existing.CreatedByUserId, existing.ConvertedCustomerID, existing.InquiryDate, existing.AgencyID })
                    .FirstOrDefaultAsync();
                lead.CreatedByUserId = stored?.CreatedByUserId;
                lead.ConvertedCustomerID = stored?.ConvertedCustomerID;
                lead.InquiryDate = stored?.InquiryDate;
                lead.AgencyID = stored?.AgencyID ?? lead.AgencyID;
                context.EFLeads.Update(lead);
                return await context.SaveChangesAsync();
            });
        }
        public async Task<int> DeleteAsync(int LeadID)
        {            
            return await ExecuteWriteAsync(async context =>
            {
                var lead = await context.EFLeads.FindAsync(LeadID);

                if (lead != null)
                {
                    lead.IsDeleted = true;                    
                }

                return await context.SaveChangesAsync();
            });
        }
        public async Task<int> UpdateStatusAsync(int LeadID, bool status)
        {            
            return await ExecuteWriteAsync(async context =>
            {
                var lead = await context.EFLeads.FindAsync(LeadID);

                if (lead != null)
                {
                    lead.IsActive = status;                    
                }
                return await context.SaveChangesAsync();
            });
        }

        /// <summary>
        /// Stores the customer created from this lead. Only ConvertedCustomerID changes. Returns 0 when the lead is missing or deleted.
        /// </summary>
        public async Task<int> SetConvertedCustomerAsync(int leadId, int customerId)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var lead = await context.EFLeads.FirstOrDefaultAsync(row => row.LeadID == leadId);
                if (lead == null || lead.IsDeleted == true)
                    return 0;

                lead.ConvertedCustomerID = customerId;
                await context.SaveChangesAsync();
                return 1;
            });
        }
        
    }
}
