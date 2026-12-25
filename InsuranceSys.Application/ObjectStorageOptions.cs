using InsuranceSys.Application.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Object-storage settings bound from configuration.
    /// Account id, bucket, and keys come only from user secrets or environment variables.
    /// </summary>
    public sealed class ObjectStorageOptions
    {
        /// <summary>Cloudflare account id used to build the R2 endpoint. Secret.</summary>
        public string AccountId { get; set; } = string.Empty;

        /// <summary>Private bucket name for the current environment. Secret.</summary>
        public string BucketName { get; set; } = string.Empty;

        /// <summary>R2 access key id. Secret.</summary>
        public string AccessKeyId { get; set; } = string.Empty;

        /// <summary>R2 secret access key. Secret.</summary>
        public string SecretAccessKey { get; set; } = string.Empty;

        /// <summary>Default pre-signed URL lifetime in minutes. Allowed range is 1 to 15.</summary>
        public int PresignedUrlMinutes { get; set; } = ObjectStorageConstants.DefaultPresignedUrlMinutes;

        /// <summary>Maximum accepted upload size in bytes.</summary>
        public long MaxUploadBytes { get; set; } = ObjectStorageConstants.DefaultMaxUploadBytes;

        /// <summary>Allowed file extensions, without a leading dot.</summary>
        public string[] AllowedExtensions { get; set; } = ObjectStorageConstants.DefaultAllowedExtensions;

        /// <summary>
        /// Builds the R2 S3-compatible endpoint host from <see cref="AccountId"/>.
        /// </summary>
        public string EndpointHost =>
            string.IsNullOrWhiteSpace(AccountId)
                ? string.Empty
                : $"{AccountId.Trim()}.{ObjectStorageConstants.EndpointHostSuffix}";

        /// <summary>
        /// Builds the HTTPS service URL for the R2 S3-compatible API.
        /// </summary>
        public string ServiceUrl =>
            string.IsNullOrWhiteSpace(EndpointHost)
                ? string.Empty
                : $"https://{EndpointHost}";
    }
}
