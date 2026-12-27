using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Owns document validation, storage, metadata, compensation, limits, and access checks.
/// </summary>
public sealed class DocumentService : IDocumentService
{
    #region Fields & Constants

    private readonly IDocumentRepository _documents;
    private readonly ICustomerService _customers;
    private readonly IFileStorageService _storage;
    private readonly IUploadContentValidator _validator;
    private readonly ObjectStorageOptions _storageOptions;
    private readonly DocumentOptions _documentOptions;
    private readonly MasterDbContext _masterDb;
    private readonly ILogger<DocumentService> _logger;

    #endregion

    #region Constructor

    /// <summary>Creates the document service for the current request.</summary>
    public DocumentService(
        IDocumentRepository documents,
        ICustomerService customers,
        IFileStorageService storage,
        IUploadContentValidator validator,
        IOptions<ObjectStorageOptions> storageOptions,
        IOptions<DocumentOptions> documentOptions,
        MasterDbContext masterDb,
        ILogger<DocumentService> logger)
    {
        _documents = documents;
        _customers = customers;
        _storage = storage;
        _validator = validator;
        _storageOptions = storageOptions.Value;
        _documentOptions = documentOptions.Value;
        _masterDb = masterDb;
        _logger = logger;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<bool> CanAccessCustomerAsync(
        DocumentActor actor,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        if (actor.AgencyId <= 0 || actor.UserId <= 0 || customerId <= 0)
            return false;

        var customer = await _customers.GetCustomerByIdAsync(customerId).ConfigureAwait(false);
        if (customer == null)
            return false;

        return CanSeeCustomer(actor, customer);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentFileDto>> ListAsync(
        DocumentActor actor,
        int customerId,
        int? policyId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessCustomerAsync(actor, customerId, cancellationToken).ConfigureAwait(false))
            return [];

        if (policyId is int requestedPolicyId)
        {
            if (!await PolicyBelongsToCustomerAsync(customerId, requestedPolicyId).ConfigureAwait(false))
                return [];

            var policyRows = await _documents.GetByPolicyAsync(actor.AgencyId, customerId, requestedPolicyId, cancellationToken)
                .ConfigureAwait(false);
            return await MapListAsync(policyRows, cancellationToken).ConfigureAwait(false);
        }

        var rows = await _documents.GetByCustomerAsync(actor.AgencyId, customerId, cancellationToken).ConfigureAwait(false);
        var customerLevel = rows.Where(row => row.PolicyID == null).ToList();
        return await MapListAsync(customerLevel, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<DocumentUploadResult> UploadAsync(
        DocumentActor actor,
        int customerId,
        int? policyId,
        IReadOnlyList<DocumentUploadItem> files,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessCustomerAsync(actor, customerId, cancellationToken).ConfigureAwait(false))
        {
            return new DocumentUploadResult
            {
                Success = false,
                Message = Constants.Documents.NotFound
            };
        }

        if (policyId is int requestedPolicyId
            && !await PolicyBelongsToCustomerAsync(customerId, requestedPolicyId).ConfigureAwait(false))
        {
            return new DocumentUploadResult
            {
                Success = false,
                Message = Constants.Documents.NotFound
            };
        }

        if (files == null || files.Count == 0)
        {
            return new DocumentUploadResult
            {
                Success = false,
                Message = Constants.Documents.InvalidReference
            };
        }

        if (files.Count > _documentOptions.MaxFilesPerRequest)
        {
            return new DocumentUploadResult
            {
                Success = false,
                Message = Constants.Documents.TooManyFilesInRequest
            };
        }

        var results = new List<DocumentUploadItemResult>(files.Count);
        foreach (var file in files)
        {
            results.Add(await UploadOneAsync(actor, customerId, policyId, file, cancellationToken).ConfigureAwait(false));
        }

        return new DocumentUploadResult
        {
            Success = results.TrueForAll(item => item.Success),
            Files = results
        };
    }

    /// <inheritdoc />
    public async Task<(bool Success, string? Url, string Message)> CreateDownloadAsync(
        DocumentActor actor,
        int documentFileId,
        bool inline,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadAuthorizedDocumentAsync(actor, documentFileId, cancellationToken).ConfigureAwait(false);
        if (document == null)
            return (false, null, Constants.Documents.NotFound);

        try
        {
            var url = await _storage.CreateDownloadUrlAsync(
                document.ObjectKey,
                SanitizeFileName(document.OriginalFileName),
                inline,
                lifetime: null,
                cancellationToken).ConfigureAwait(false);

            return (true, url, string.Empty);
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Document download failed AgencyId={AgencyId} UserId={UserId} DocumentFileId={DocumentFileId}",
                actor.AgencyId, actor.UserId, document.DocumentFileID);
            return (false, null, Constants.Documents.StorageUnavailable);
        }
    }

    /// <inheritdoc />
    public async Task<(bool Success, byte[]? Content, string ContentType, string FileName, string Message)> OpenDownloadAsync(
        DocumentActor actor,
        int documentFileId,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadAuthorizedDocumentAsync(actor, documentFileId, cancellationToken).ConfigureAwait(false);
        if (document == null)
            return (false, null, string.Empty, string.Empty, Constants.Documents.NotFound);

        try
        {
            var content = await _storage.DownloadAsync(document.ObjectKey, cancellationToken).ConfigureAwait(false);
            var contentType = string.IsNullOrWhiteSpace(document.ContentType)
                ? "application/octet-stream"
                : document.ContentType;
            return (true, content, contentType, SanitizeFileName(document.OriginalFileName), string.Empty);
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Document download failed AgencyId={AgencyId} UserId={UserId} DocumentFileId={DocumentFileId}",
                actor.AgencyId, actor.UserId, document.DocumentFileID);
            return (false, null, string.Empty, string.Empty, Constants.Documents.StorageUnavailable);
        }
    }

    /// <inheritdoc />
    public async Task<(bool Success, string Message)> DeleteAsync(
        DocumentActor actor,
        int documentFileId,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadAuthorizedDocumentAsync(actor, documentFileId, cancellationToken).ConfigureAwait(false);
        if (document == null)
            return (false, Constants.Documents.NotFound);

        var rows = await _documents.SoftDeleteAsync(actor.AgencyId, documentFileId, actor.UserId, cancellationToken)
            .ConfigureAwait(false);
        if (rows <= 0)
            return (false, Constants.Documents.DeleteFailed);

        if (_documentOptions.DeleteObjectOnRemove)
        {
            try
            {
                await _storage.DeleteAsync(document.ObjectKey, cancellationToken).ConfigureAwait(false);
            }
            catch (StorageException ex)
            {
                _logger.LogError(ex, "Document object delete failed AgencyId={AgencyId} UserId={UserId} DocumentFileId={DocumentFileId}",
                    actor.AgencyId, actor.UserId, document.DocumentFileID);
            }
        }

        return (true, Constants.Documents.DeleteSucceeded);
    }

    #endregion

    #region Private Helpers

    private async Task<DocumentUploadItemResult> UploadOneAsync(
        DocumentActor actor,
        int customerId,
        int? policyId,
        DocumentUploadItem file,
        CancellationToken cancellationToken)
    {
        var originalName = SanitizeFileName(file.OriginalFileName);
        var result = new DocumentUploadItemResult { OriginalFileName = originalName };

        if (!IsConfiguredType(file.DocumentTypeCode, policyId.HasValue))
        {
            result.Message = Constants.Documents.InvalidDocumentType;
            return result;
        }

        var validation = _validator.Validate(file.OriginalFileName, file.Length, file.Content);
        if (!validation.Success)
        {
            result.Message = validation.Reason;
            return result;
        }

        var existingCount = await CountExistingAsync(actor.AgencyId, customerId, policyId, cancellationToken)
            .ConfigureAwait(false);
        var limit = policyId.HasValue ? _documentOptions.MaxFilesPerPolicy : _documentOptions.MaxFilesPerCustomer;
        if (existingCount >= limit)
        {
            result.Message = policyId.HasValue
                ? Constants.Documents.PolicyFileLimitReached
                : Constants.Documents.CustomerFileLimitReached;
            return result;
        }

        var displayName = ResolveDisplayName(file.DisplayName, originalName);
        if (displayName.Length > _documentOptions.MaxDisplayNameLength)
        {
            result.Message = Constants.Documents.DisplayNameTooLong;
            return result;
        }

        var extension = NormalizeExtension(Path.GetExtension(file.OriginalFileName));
        string objectKey;
        try
        {
            objectKey = StorageKeyBuilder.BuildPolicyDocumentKey(
                actor.AgencyId,
                customerId,
                policyId,
                extension,
                _storageOptions.AllowedExtensions);
        }
        catch (ArgumentException)
        {
            result.Message = "The file extension is not allowed.";
            return result;
        }

        StoredObjectInfo stored;
        try
        {
            stored = await _storage.UploadAsync(
                objectKey,
                file.Content,
                ContentTypeFor(extension),
                cancellationToken).ConfigureAwait(false);
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Document upload failed AgencyId={AgencyId} UserId={UserId} CustomerId={CustomerId}",
                actor.AgencyId, actor.UserId, customerId);
            result.Message = Constants.Documents.StorageUnavailable;
            return result;
        }

        var entity = new DocumentFileEntity
        {
            AgencyID = actor.AgencyId,
            CustomerID = customerId,
            PolicyID = policyId,
            DocumentTypeCode = file.DocumentTypeCode.Trim(),
            DisplayName = displayName,
            OriginalFileName = originalName,
            ObjectKey = stored.ObjectKey,
            ContentType = ContentTypeFor(extension),
            FileExtension = extension,
            SizeBytes = stored.SizeBytes,
            Sha256 = stored.Sha256,
            UploadedByUserId = actor.UserId
        };

        int documentFileId;
        try
        {
            documentFileId = await _documents.InsertAsync(entity, cancellationToken).ConfigureAwait(false);
            if (documentFileId <= 0)
                throw new InvalidOperationException(Constants.Documents.StorageUnavailable);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Document metadata insert failed AgencyId={AgencyId} UserId={UserId} CustomerId={CustomerId}",
                actor.AgencyId, actor.UserId, customerId);
            await CompensateUploadAsync(stored.ObjectKey, cancellationToken).ConfigureAwait(false);
            result.Message = Constants.Documents.StorageUnavailable;
            return result;
        }

        var saved = await _documents.GetByIdAsync(actor.AgencyId, documentFileId, cancellationToken).ConfigureAwait(false);
        result.Success = true;
        result.Message = Constants.Documents.UploadSucceeded;
        result.Document = saved == null
            ? null
            : (await MapListAsync([saved], cancellationToken).ConfigureAwait(false)).FirstOrDefault();
        return result;
    }

    private async Task CompensateUploadAsync(string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            await _storage.DeleteAsync(objectKey, cancellationToken).ConfigureAwait(false);
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Document compensation delete failed");
        }
    }

    private async Task<DocumentFileRecord?> LoadAuthorizedDocumentAsync(
        DocumentActor actor,
        int documentFileId,
        CancellationToken cancellationToken)
    {
        if (actor.AgencyId <= 0 || actor.UserId <= 0 || documentFileId <= 0)
            return null;

        var document = await _documents.GetByIdAsync(actor.AgencyId, documentFileId, cancellationToken).ConfigureAwait(false);
        if (document == null)
            return null;

        if (!await CanAccessCustomerAsync(actor, document.CustomerID, cancellationToken).ConfigureAwait(false))
        {
            _logger.LogWarning(
                "Document access denied AgencyId={AgencyId} UserId={UserId} DocumentFileId={DocumentFileId}",
                actor.AgencyId,
                actor.UserId,
                documentFileId);
            return null;
        }

        if (document.PolicyID is int policyId
            && !await PolicyBelongsToCustomerAsync(document.CustomerID, policyId).ConfigureAwait(false))
            return null;

        return document;
    }

    private async Task<bool> PolicyBelongsToCustomerAsync(int customerId, int policyId)
    {
        var policies = await _customers.GetPolicyDetailsByCustomerAsync(customerId).ConfigureAwait(false);
        return policies.Any(policy => policy.PolicyId == policyId);
    }

    private async Task<int> CountExistingAsync(int agencyId, int customerId, int? policyId, CancellationToken cancellationToken)
    {
        if (policyId is int requestedPolicyId)
        {
            var policyRows = await _documents.GetByPolicyAsync(agencyId, customerId, requestedPolicyId, cancellationToken)
                .ConfigureAwait(false);
            return policyRows.Count;
        }

        var rows = await _documents.GetByCustomerAsync(agencyId, customerId, cancellationToken).ConfigureAwait(false);
        return rows.Count(row => row.PolicyID == null);
    }

    private async Task<IReadOnlyList<DocumentFileDto>> MapListAsync(
        IReadOnlyList<DocumentFileRecord> rows,
        CancellationToken cancellationToken)
    {
        var userIds = rows.Select(row => row.UploadedByUserId).Distinct().ToList();
        var names = await LoadUserNamesAsync(userIds, cancellationToken).ConfigureAwait(false);
        var mapped = new List<DocumentFileDto>(rows.Count);
        foreach (var row in rows)
        {
            mapped.Add(new DocumentFileDto
            {
                DocumentToken = Cryptography.EncryptUtf16UrlSafe(row.DocumentFileID.ToString()),
                CustomerToken = Cryptography.EncryptUtf16UrlSafe(row.CustomerID.ToString()),
                PolicyToken = row.PolicyID is int policyId
                    ? Cryptography.EncryptUtf16UrlSafe(policyId.ToString())
                    : string.Empty,
                DocumentTypeCode = row.DocumentTypeCode,
                DocumentTypeLabel = ResolveTypeLabel(row.DocumentTypeCode, row.PolicyID.HasValue),
                DisplayName = row.DisplayName,
                OriginalFileName = SanitizeFileName(row.OriginalFileName),
                SizeBytes = row.SizeBytes,
                UploadedOn = row.UploadedOn,
                UploadedByName = names.GetValueOrDefault(row.UploadedByUserId, string.Empty),
                PolicyNumber = row.PolicyNumber,
                InsuranceType = row.InsuranceType
            });
        }

        return mapped;
    }

    private async Task<Dictionary<int, string>> LoadUserNamesAsync(List<int> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
            return [];

        var users = await _masterDb.AgencyUsers.AsNoTracking()
            .Where(user => userIds.Contains(user.UserId))
            .Select(user => new { user.UserId, user.DisplayName, user.FirstName, user.LastName, user.Username })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var names = new Dictionary<int, string>();
        foreach (var user in users)
        {
            var display = user.DisplayName;
            if (string.IsNullOrWhiteSpace(display))
                display = string.Join(" ", new[] { user.FirstName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));
            if (string.IsNullOrWhiteSpace(display))
                display = user.Username;
            names[user.UserId] = display ?? string.Empty;
        }

        return names;
    }

    /// <summary>
    /// AgencyAdmin may open any live customer in the tenant.
    /// Customer pages authorize AgencyAdmin only, and Customer_GetAll does not filter by AssignedTo.
    /// </summary>
    private static bool CanSeeCustomer(DocumentActor actor, CustomerEntity customer)
    {
        _ = customer;
        return actor.IsAgencyAdmin;
    }

    private bool IsConfiguredType(string? code, bool policyScope)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var types = policyScope ? _documentOptions.PolicyDocumentTypes : _documentOptions.CustomerDocumentTypes;
        return types.Any(type => string.Equals(type.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private string ResolveTypeLabel(string code, bool policyScope)
    {
        var types = policyScope ? _documentOptions.PolicyDocumentTypes : _documentOptions.CustomerDocumentTypes;
        var match = types.FirstOrDefault(type => string.Equals(type.Code, code, StringComparison.OrdinalIgnoreCase));
        return match?.Label ?? code;
    }

    private string ResolveDisplayName(string? displayName, string originalFileName)
    {
        var typed = displayName?.Trim();
        if (!string.IsNullOrWhiteSpace(typed))
            return typed;

        var withoutExtension = Path.GetFileNameWithoutExtension(originalFileName);
        return string.IsNullOrWhiteSpace(withoutExtension) ? originalFileName : withoutExtension;
    }

    private static string SanitizeFileName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            return "document";

        Span<char> buffer = stackalloc char[Math.Min(name.Length, 255)];
        var written = 0;
        foreach (var ch in name)
        {
            if (written >= buffer.Length)
                break;
            if (ch is '"' or '\\' or '\r' or '\n' || char.IsControl(ch))
                continue;
            buffer[written++] = ch;
        }

        return written == 0 ? "document" : new string(buffer[..written]);
    }

    private static string NormalizeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return string.Empty;

        return extension.Trim().TrimStart('.').ToLowerInvariant();
    }

    private static string ContentTypeFor(string extension) => extension switch
    {
        "pdf" => "application/pdf",
        "jpg" or "jpeg" => "image/jpeg",
        "png" => "image/png",
        "webp" => "image/webp",
        "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "doc" => "application/msword",
        "xls" => "application/vnd.ms-excel",
        _ => "application/octet-stream"
    };

    #endregion
}
