using System.Collections.Immutable;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.EntityFrameworkCore;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>Implements Lead operations against the verified request tenant.</summary>
public sealed class LeadRepository(IEFdbContextProvider contextProvider, IAdoNetDBContext dbContext)
    : SharedEFdbContextRepositoryBase(contextProvider), ILeadService
{
    /// <inheritdoc />
    public Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> parameters) =>
        dbContext.GetDataSetAsync(parameters, CommandType.StoredProcedure, "Lead_GetAll");

    /// <inheritdoc />
    public Task<LeadEntity?> GetByIdAsync(int leadId, int agencyId) =>
        ExecuteReadAsync(context => MutableLeads(context, agencyId).AsNoTracking()
            .FirstOrDefaultAsync(lead => lead.LeadID == leadId));

    /// <inheritdoc />
    public async Task<HashSet<int>> GetMutableIdsAsync(int[] leadIds, int agencyId)
    {
        var ids = await ExecuteReadAsync(context => MutableLeads(context, agencyId)
            .Where(lead => leadIds.Contains(lead.LeadID)).Select(lead => lead.LeadID).ToListAsync());
        return ids.ToHashSet();
    }

    /// <inheritdoc />
    public Task<List<DropdownItemDto>> GetPolicyTypesAsync(int agencyId) =>
        ExecuteReadAsync(context => PolicyTypes(context, agencyId).OrderBy(type => type.InsuranceType)
            .Select(type => new DropdownItemDto { Value = type.InsuranceTypeId.ToString(), Text = type.InsuranceType })
            .ToListAsync());

    /// <inheritdoc />
    public Task<List<DropdownItemDto>> GetCompaniesAsync(int policyTypeId, int agencyId) =>
        ExecuteReadAsync(context =>
            (from mapping in context.EFMappingCompanyInsuranceType
             join company in context.EFCompanies on mapping.CompanyID equals company.CompanyID
             join type in PolicyTypes(context, agencyId) on mapping.InsuranceTypeId equals type.InsuranceTypeId
             where mapping.InsuranceTypeId == policyTypeId && mapping.IsActive
                 && (mapping.AgencyID == null || mapping.AgencyID == agencyId)
                 && !company.IsDeleted && (company.AgencyID == null || company.AgencyID == agencyId)
             select new DropdownItemDto { Value = company.CompanyID.ToString(), Text = company.CompanyName })
            .Distinct().OrderBy(company => company.Text).ToListAsync());

    /// <inheritdoc />
    public Task<List<DropdownItemDto>> GetStatusesAsync(int agencyId) =>
        ExecuteReadAsync(context => context.EFLeadStatus
            .Where(status => status.IsActive && !status.IsDeleted && status.LeadStatusID > 0
                && status.LeadStatusID <= short.MaxValue && (status.AgencyID == null || status.AgencyID == agencyId))
            .OrderBy(status => status.LeadStatus)
            .Select(status => new DropdownItemDto { Value = status.LeadStatusID.ToString(), Text = status.LeadStatus })
            .ToListAsync());

    /// <inheritdoc />
    public Task<int> AddAsync(LeadEntity lead) =>
        ExecuteWriteAsync(async context =>
        {
            lead.InquiryDate = DateTime.UtcNow;
            context.EFLeads.Add(lead);
            return await context.SaveChangesAsync();
        });

    /// <inheritdoc />
    public Task<int> UpdateAsync(LeadEntity lead, int agencyId, int? originalAssignee, int? newAssignee) =>
        ExecuteWriteAsync(context =>
        {
            var target = MutableLeads(context, agencyId).Where(row => row.LeadID == lead.LeadID);
            if (newAssignee.HasValue)
                target = target.Where(row => row.AssignedTo == originalAssignee);

            return target.ExecuteUpdateAsync(setters =>
            {
                setters.SetProperty(row => row.FirstName, lead.FirstName)
                    .SetProperty(row => row.LastName, lead.LastName)
                    .SetProperty(row => row.PhoneNumber, lead.PhoneNumber)
                    .SetProperty(row => row.PolicyTypeID, lead.PolicyTypeID)
                    .SetProperty(row => row.CompanyID, lead.CompanyID)
                    .SetProperty(row => row.Email, lead.Email)
                    .SetProperty(row => row.LeadStatus, lead.LeadStatus)
                    .SetProperty(row => row.LeadSource, lead.LeadSource)
                    .SetProperty(row => row.NextFollowUpDate, lead.NextFollowUpDate)
                    .SetProperty(row => row.Address, lead.Address)
                    .SetProperty(row => row.Notes, lead.Notes)
                    .SetProperty(row => row.AgencyID, row => row.AgencyID ?? agencyId);

                if (newAssignee.HasValue)
                    setters.SetProperty(row => row.AssignedTo, newAssignee);
            });
        });

    /// <inheritdoc />
    public Task<int> DeleteAsync(int leadId, int agencyId) =>
        ExecuteWriteAsync(context => MutableLeads(context, agencyId).Where(row => row.LeadID == leadId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.IsDeleted, true)));

    /// <inheritdoc />
    public Task<int> AssignAsync(int leadId, int agencyId, int? originalAssignee, int newAssignee) =>
        ExecuteWriteAsync(context => MutableLeads(context, agencyId)
            .Where(row => row.LeadID == leadId && row.AssignedTo == originalAssignee)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.AssignedTo, newAssignee)));

    /// <inheritdoc />
    public async Task<LeadConversionResult> ConvertAsync(int leadId, int agencyId, int converterId, bool canOpenCustomer)
    {
        var context = await GetContextAsync();
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            CustomerEntity? customer = null;
            try
            {
                // Hold the lead key lock from eligibility check through the final link.
                var lead = await context.EFLeads.FromSqlInterpolated(
                    $"SELECT * FROM dbo.LeadManagement WITH (UPDLOCK, HOLDLOCK) WHERE LeadID = {leadId}")
                    .AsNoTracking().SingleOrDefaultAsync(row => row.IsDeleted != true
                        && (row.AgencyID == null || row.AgencyID == agencyId));

                if (lead == null)
                    return new LeadConversionResult(LeadConversionOutcome.LeadNotFound);

                var links = context.EFCustomers.AsNoTracking().Where(row => row.LeadID == leadId);
                if (lead.ConvertedCustomerID.HasValue || await links.AnyAsync())
                {
                    string? token = null;
                    if (canOpenCustomer && lead.ConvertedCustomerID.HasValue)
                    {
                        var existing = await links.OrderBy(row => row.CustomerID).Take(2)
                            .Select(row => new { row.CustomerID, row.IsDeleted, row.AgencyID, row.EncryptedCustomerId })
                            .ToListAsync();
                        if (existing.Count == 1 && existing[0].CustomerID == lead.ConvertedCustomerID
                            && !existing[0].IsDeleted && (existing[0].AgencyID == null || existing[0].AgencyID == agencyId))
                            token = existing[0].EncryptedCustomerId;
                    }

                    return new LeadConversionResult(LeadConversionOutcome.AlreadyConverted, token);
                }

                customer = BuildCustomer(lead, agencyId, converterId);
                context.EFCustomers.Add(customer);
                await context.SaveChangesAsync();
                customer.EncryptedCustomerId = Cryptography.EncryptUtf16UrlSafe(
                    customer.CustomerID.ToString(CultureInfo.InvariantCulture));
                await context.SaveChangesAsync();

                var linked = await context.EFLeads
                    .Where(row => row.LeadID == leadId && row.IsDeleted != true && row.ConvertedCustomerID == null
                        && (row.AgencyID == null || row.AgencyID == agencyId))
                    .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.ConvertedCustomerID, customer.CustomerID));

                if (linked != 1)
                    throw new InvalidOperationException("The lead conversion link could not be written.");

                await transaction.CommitAsync();
                return new LeadConversionResult(LeadConversionOutcome.Converted,
                    canOpenCustomer ? customer.EncryptedCustomerId : null);
            }
            finally
            {
                // A retry must create a fresh entity and recheck both links after an uncertain commit.
                if (customer != null)
                    context.Entry(customer).State = EntityState.Detached;
            }
        });
    }

    private static IQueryable<LeadEntity> MutableLeads(EfdbContext context, int agencyId) =>
        context.EFLeads.Where(lead => lead.IsDeleted != true && lead.ConvertedCustomerID == null
            && (lead.AgencyID == null || lead.AgencyID == agencyId)
            && !context.EFCustomers.Any(customer => customer.LeadID == lead.LeadID));

    private static IQueryable<InsuranceTypeEntity> PolicyTypes(EfdbContext context, int agencyId) =>
        context.EFInsuranceTypes.Where(type => type.IsActive && !type.IsDeleted
            && (type.AgencyID == null || type.AgencyID == agencyId));

    private static CustomerEntity BuildCustomer(LeadEntity lead, int agencyId, int converterId)
    {
        var address = lead.Address;
        var limit = Constants.LeadConversion.AddressLineLength;
        var now = DateTime.UtcNow;
        return new CustomerEntity
        {
            FirstName = lead.FirstName ?? string.Empty,
            LastName = lead.LastName,
            Phone = Regex.IsMatch(lead.PhoneNumber ?? string.Empty, Constants.LeadConversion.MobilePhonePattern)
                ? lead.PhoneNumber!
                : string.Empty,
            Email = lead.Email,
            AddressLine1 = string.IsNullOrEmpty(address) ? null : address[..Math.Min(limit, address.Length)],
            AddressLine2 = address?.Length > limit ? address.Substring(limit, Math.Min(limit, address.Length - limit)) : null,
            LeadID = lead.LeadID,
            CreatedOn = now,
            UpdatedOn = now,
            IsActive = true,
            AgencyID = agencyId,
            CreatedByUserId = converterId,
            AssignedTo = lead.AssignedTo
        };
    }
}
