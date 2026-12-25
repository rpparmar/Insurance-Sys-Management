using System.Collections.Immutable;
using System.Data;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database.Interface;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Calls the DocumentFile stored procedures on the current tenant connection.
/// </summary>
public sealed class DocumentRepository : IDocumentRepository
{
    #region Fields & Constants

    private readonly IAdoNetDBContext _dbcontext;

    #endregion

    #region Constructor

    /// <summary>Creates the document repository for the current request's tenant connection.</summary>
    public DocumentRepository(IAdoNetDBContext dbcontext)
    {
        _dbcontext = dbcontext;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<int> InsertAsync(DocumentFileEntity document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        cancellationToken.ThrowIfCancellationRequested();

        var parameters = new Dictionary<string, object>
        {
            ["@AgencyID"] = document.AgencyID,
            ["@CustomerID"] = document.CustomerID,
            ["@DocumentTypeCode"] = document.DocumentTypeCode,
            ["@DisplayName"] = document.DisplayName,
            ["@OriginalFileName"] = document.OriginalFileName,
            ["@ObjectKey"] = document.ObjectKey,
            ["@ContentType"] = document.ContentType,
            ["@FileExtension"] = document.FileExtension,
            ["@SizeBytes"] = document.SizeBytes,
            ["@Sha256"] = document.Sha256,
            ["@UploadedByUserId"] = document.UploadedByUserId
        };

        if (document.PolicyID is int policyId && policyId > 0)
            parameters["@PolicyID"] = policyId;

        var insertedId = await _dbcontext.ExecuteScalarAsync<int>(
            parameters.ToImmutableDictionary(),
            CommandType.StoredProcedure,
            "DocumentFile_Insert").ConfigureAwait(false);

        return insertedId;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentFileRecord>> GetByCustomerAsync(
        int agencyId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await _dbcontext.GetListAsync<DocumentFileRecord>(
            new Dictionary<string, object>
            {
                ["@AgencyID"] = agencyId,
                ["@CustomerID"] = customerId
            }.ToImmutableDictionary(),
            CommandType.StoredProcedure,
            "DocumentFile_GetByCustomer").ConfigureAwait(false);

        return rows;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentFileRecord>> GetByPolicyAsync(
        int agencyId,
        int customerId,
        int policyId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await _dbcontext.GetListAsync<DocumentFileRecord>(
            new Dictionary<string, object>
            {
                ["@AgencyID"] = agencyId,
                ["@CustomerID"] = customerId,
                ["@PolicyID"] = policyId
            }.ToImmutableDictionary(),
            CommandType.StoredProcedure,
            "DocumentFile_GetByPolicy").ConfigureAwait(false);

        return rows;
    }

    /// <inheritdoc />
    public async Task<DocumentFileRecord?> GetByIdAsync(
        int agencyId,
        int documentFileId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _dbcontext.GetObjectAsync<DocumentFileRecord>(
            new Dictionary<string, object>
            {
                ["@AgencyID"] = agencyId,
                ["@DocumentFileID"] = documentFileId
            }.ToImmutableDictionary(),
            CommandType.StoredProcedure,
            "DocumentFile_GetById").ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> SoftDeleteAsync(
        int agencyId,
        int documentFileId,
        int deletedByUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await _dbcontext.ExecuteScalarAsync<int>(
            new Dictionary<string, object>
            {
                ["@AgencyID"] = agencyId,
                ["@DocumentFileID"] = documentFileId,
                ["@DeletedByUserId"] = deletedByUserId
            }.ToImmutableDictionary(),
            CommandType.StoredProcedure,
            "DocumentFile_SoftDelete").ConfigureAwait(false);

        return rows;
    }

    #endregion
}
