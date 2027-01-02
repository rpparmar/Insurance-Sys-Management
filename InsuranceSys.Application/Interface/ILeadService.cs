using System.Collections.Immutable;
using System.Data;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;

namespace InsuranceSys.Application.Interface;

/// <summary>Tenant-local Lead listing, form data, and mutations.</summary>
public interface ILeadService
{
    Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> parameters);
    Task<LeadEntity?> GetByIdAsync(int leadId, int agencyId);
    Task<HashSet<int>> GetMutableIdsAsync(int[] leadIds, int agencyId);
    Task<List<DropdownItemDto>> GetPolicyTypesAsync(int agencyId);
    Task<List<DropdownItemDto>> GetCompaniesAsync(int policyTypeId, int agencyId);
    Task<List<DropdownItemDto>> GetStatusesAsync(int agencyId);
    Task<int> AddAsync(LeadEntity lead);
    Task<int> UpdateAsync(LeadEntity lead, int agencyId, int? originalAssignee, int? newAssignee);
    Task<int> DeleteAsync(int leadId, int agencyId);
    Task<int> AssignAsync(int leadId, int agencyId, int? originalAssignee, int newAssignee);
    Task<LeadConversionResult> ConvertAsync(int leadId, int agencyId, int converterId, bool canOpenCustomer);
}
