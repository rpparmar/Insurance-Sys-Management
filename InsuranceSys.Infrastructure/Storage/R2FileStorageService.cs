using System.Net;
using System.Security.Cryptography;
using Amazon.S3;
using Amazon.S3.Model;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Storage
{
    /// <summary>
    /// Cloudflare R2 implementation of <see cref="IFileStorageService"/> using the S3-compatible API.
    /// </summary>
    public sealed class R2FileStorageService : IFileStorageService
    {
        #region Fields & Constants

        private readonly IAmazonS3 _s3Client;
        private readonly ObjectStorageOptions _options;
        private readonly ILogger<R2FileStorageService> _logger;

        #endregion

        #region Constructor

        /// <summary>Creates the R2 storage service from the shared S3 client and validated options.</summary>
        public R2FileStorageService(
            IAmazonS3 s3Client,
            IOptions<ObjectStorageOptions> options,
            ILogger<R2FileStorageService> logger)
        {
            _s3Client = s3Client ?? throw new ArgumentNullException(nameof(s3Client));
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public async Task<StoredObjectInfo> UploadAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);
            ArgumentNullException.ThrowIfNull(content);

            cancellationToken.ThrowIfCancellationRequested();

            // R2 rejects STREAMING-AWS4-HMAC-SHA256-PAYLOAD. Buffer the file so the
            // request body is seekable, then send a single signed HTTPS payload.
            await using var payload = new MemoryStream();
            await content.CopyToAsync(payload, cancellationToken).ConfigureAwait(false);
            payload.Position = 0;

            var sha256 = Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();
            payload.Position = 0;

            var request = new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = objectKey,
                InputStream = payload,
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
                AutoCloseStream = false,
                AutoResetStreamPosition = false,
                UseChunkEncoding = false,
                DisablePayloadSigning = true
            };
            request.Headers.ContentLength = payload.Length;

            try
            {
                await _s3Client.PutObjectAsync(request, cancellationToken).ConfigureAwait(false);
                return new StoredObjectInfo(objectKey, payload.Length, sha256);
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                throw MapFailure(ex, "upload");
            }
        }

        /// <inheritdoc />
        public Task<string> CreateDownloadUrlAsync(
            string objectKey,
            string downloadFileName,
            bool inline,
            TimeSpan? lifetime,
            CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);
            cancellationToken.ThrowIfCancellationRequested();

            var expires = DateTime.UtcNow.Add(ResolveLifetime(lifetime));
            var dispositionType = inline ? "inline" : "attachment";
            var safeFileName = SanitizeDownloadFileName(downloadFileName);

            var request = new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = objectKey,
                Verb = HttpVerb.GET,
                Expires = expires,
                Protocol = Protocol.HTTPS,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = $"{dispositionType}; filename=\"{safeFileName}\""
                }
            };

            try
            {
                var url = _s3Client.GetPreSignedURL(request);
                return Task.FromResult(url);
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                throw MapFailure(ex, "create download URL");
            }
        }

        /// <inheritdoc />
        public async Task<byte[]> DownloadAsync(string objectKey, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);

            try
            {
                using var response = await _s3Client.GetObjectAsync(_options.BucketName, objectKey, cancellationToken).ConfigureAwait(false);
                await using var buffer = new MemoryStream();
                await response.ResponseStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
                return buffer.ToArray();
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                throw MapFailure(ex, "download");
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);

            try
            {
                await _s3Client.GetObjectMetadataAsync(_options.BucketName, objectKey, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (AmazonS3Exception ex) when (IsMissingObject(ex))
            {
                return false;
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                throw MapFailure(ex, "exists");
            }
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(objectKey);

            try
            {
                await _s3Client.DeleteObjectAsync(_options.BucketName, objectKey, cancellationToken).ConfigureAwait(false);
            }
            catch (AmazonS3Exception ex) when (IsMissingObject(ex))
            {
                // Deleting a missing key is not an error.
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                throw MapFailure(ex, "delete");
            }
        }

        #endregion

        #region Private Helpers

        private TimeSpan ResolveLifetime(TimeSpan? lifetime)
        {
            var requestedMinutes = lifetime?.TotalMinutes ?? _options.PresignedUrlMinutes;
            if (requestedMinutes <= 0)
                requestedMinutes = _options.PresignedUrlMinutes;

            var cappedMinutes = Math.Min(requestedMinutes, ObjectStorageConstants.MaxPresignedUrlMinutes);
            if (cappedMinutes < ObjectStorageConstants.MinPresignedUrlMinutes)
                cappedMinutes = ObjectStorageConstants.MinPresignedUrlMinutes;

            return TimeSpan.FromMinutes(cappedMinutes);
        }

        private static string SanitizeDownloadFileName(string? downloadFileName)
        {
            var name = Path.GetFileName(downloadFileName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                return ObjectStorageInfrastructureConstants.DefaultDownloadFileName;

            Span<char> buffer = stackalloc char[name.Length];
            var written = 0;
            foreach (var ch in name)
            {
                if (ch is '"' or '\\' or '\r' or '\n' || char.IsControl(ch))
                    continue;

                buffer[written++] = ch;
            }

            return written == 0
                ? ObjectStorageInfrastructureConstants.DefaultDownloadFileName
                : new string(buffer[..written]);
        }

        private StorageException MapFailure(Exception exception, string operation)
        {
            if (exception is AmazonS3Exception s3Exception)
            {
                _logger.LogError(
                    s3Exception,
                    "Object storage {Operation} failed. ErrorCode {ErrorCode} RequestId {RequestId}",
                    operation,
                    s3Exception.ErrorCode,
                    s3Exception.RequestId);
            }
            else
            {
                _logger.LogError(exception, "Object storage {Operation} failed.", operation);
            }

            return new StorageException(exception);
        }

        private static bool IsProviderFailure(Exception exception) =>
            exception is AmazonS3Exception
                or Amazon.Runtime.AmazonServiceException
                or Amazon.Runtime.AmazonClientException
                or HttpRequestException
                or IOException
                or TimeoutException;

        private static bool IsMissingObject(AmazonS3Exception exception) =>
            exception.StatusCode == HttpStatusCode.NotFound
            || string.Equals(exception.ErrorCode, ObjectStorageInfrastructureConstants.NoSuchKeyErrorCode, StringComparison.OrdinalIgnoreCase)
            || string.Equals(exception.ErrorCode, ObjectStorageInfrastructureConstants.NotFoundErrorCode, StringComparison.OrdinalIgnoreCase);

        #endregion
    }
}
