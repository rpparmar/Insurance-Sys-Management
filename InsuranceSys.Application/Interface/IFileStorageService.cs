using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Stores and retrieves private objects. Callers never receive a public bucket URL.
    /// </summary>
    public interface IFileStorageService
    {
        /// <summary>
        /// Writes one object and returns its key, size in bytes, and SHA-256 hex of the content.
        /// </summary>
        /// <param name="objectKey">Server-generated object key.</param>
        /// <param name="content">Readable content stream.</param>
        /// <param name="contentType">MIME type stored with the object.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<StoredObjectInfo> UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken);

        /// <summary>
        /// Returns a pre-signed HTTPS GET URL. Lifetime defaults to the configured minutes and is capped at 15 minutes.
        /// The response sets Content-Disposition to inline or attachment with a sanitized download file name.
        /// </summary>
        /// <param name="objectKey">Object key to download.</param>
        /// <param name="downloadFileName">File name placed in Content-Disposition after sanitizing.</param>
        /// <param name="inline">True for inline display; false for attachment download.</param>
        /// <param name="lifetime">Optional lifetime. Null uses the configured default. Values above 15 minutes are capped.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<string> CreateDownloadUrlAsync(string objectKey, string downloadFileName, bool inline, TimeSpan? lifetime, CancellationToken cancellationToken);

        /// <summary>
        /// Reads one private object into memory. Callers authorize the request before this read.
        /// </summary>
        /// <param name="objectKey">Object key to read.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<byte[]> DownloadAsync(string objectKey, CancellationToken cancellationToken);

        /// <summary>
        /// True when the object key exists in the private bucket.
        /// </summary>
        /// <param name="objectKey">Object key to check.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken);

        /// <summary>
        /// Deletes one object. Deleting a missing key is not an error.
        /// </summary>
        /// <param name="objectKey">Object key to delete.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task DeleteAsync(string objectKey, CancellationToken cancellationToken);
    }
}
