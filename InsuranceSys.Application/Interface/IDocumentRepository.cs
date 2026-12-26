using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Tenant stored-procedure access for document metadata.
/// </summary>
public interface IDocumentRepository
{
    /// <summary>Inserts one metadata row and returns the new identity.</summary>
    Task<int> InsertAsync(DocumentFileEntity document, CancellationToken cancellationToken = default);

    /// <summary>Lists customer-level and policy-level documents for one customer.</summary>
    Task<IReadOnlyList<DocumentFileRecord>> GetByCustomerAsync(int agencyId, int customerId, CancellationToken cancellationToken = default);

    /// <summary>Lists documents for one policy.</summary>
    Task<IReadOnlyList<DocumentFileRecord>> GetByPolicyAsync(int agencyId, int customerId, int policyId, CancellationToken cancellationToken = default);

    /// <summary>Loads one live document in the agency, or null.</summary>
    Task<DocumentFileRecord?> GetByIdAsync(int agencyId, int documentFileId, CancellationToken cancellationToken = default);

    /// <summary>Soft-deletes one live document. Returns rows affected.</summary>
    Task<int> SoftDeleteAsync(int agencyId, int documentFileId, int deletedByUserId, CancellationToken cancellationToken = default);
}
