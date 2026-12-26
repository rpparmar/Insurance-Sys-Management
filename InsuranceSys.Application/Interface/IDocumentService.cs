using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Customer and policy document use cases: validation, storage, metadata, and access.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// True when the actor may open the customer under the existing customer visibility rule.
    /// </summary>
    Task<bool> CanAccessCustomerAsync(DocumentActor actor, int customerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists documents for a customer, or for one policy when <paramref name="policyId"/> is set.
    /// </summary>
    Task<IReadOnlyList<DocumentFileDto>> ListAsync(DocumentActor actor, int customerId, int? policyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Uploads each file independently. One bad file does not block the others.
    /// </summary>
    Task<DocumentUploadResult> UploadAsync(
        DocumentActor actor,
        int customerId,
        int? policyId,
        IReadOnlyList<DocumentUploadItem> files,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authorizes the actor, then returns a short-lived download URL and the sanitized file name.
    /// </summary>
    Task<(bool Success, string? Url, string Message)> CreateDownloadAsync(
        DocumentActor actor,
        int documentFileId,
        bool inline,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authorizes the actor, then returns the file bytes, content type, and sanitized file name.
    /// </summary>
    Task<(bool Success, byte[]? Content, string ContentType, string FileName, string Message)> OpenDownloadAsync(
        DocumentActor actor,
        int documentFileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes a document the actor may access. Optionally deletes the stored object.
    /// </summary>
    Task<(bool Success, string Message)> DeleteAsync(
        DocumentActor actor,
        int documentFileId,
        CancellationToken cancellationToken = default);
}
