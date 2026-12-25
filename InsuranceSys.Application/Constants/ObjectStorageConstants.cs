namespace InsuranceSys.Application.Constants
{
    /// <summary>
    /// Configuration keys, defaults, and safe messages for Cloudflare R2 object storage.
    /// Secret values are never stored here.
    /// </summary>
    public static class ObjectStorageConstants
    {
        /// <summary>Configuration section that holds object-storage settings.</summary>
        public const string SectionName = "ObjectStorage";

        /// <summary>Default lifetime of a pre-signed download URL, in minutes.</summary>
        public const int DefaultPresignedUrlMinutes = 5;

        /// <summary>Longest lifetime a pre-signed download URL may have, in minutes.</summary>
        public const int MaxPresignedUrlMinutes = 15;

        /// <summary>Shortest lifetime a pre-signed download URL may have, in minutes.</summary>
        public const int MinPresignedUrlMinutes = 1;

        /// <summary>Default maximum upload size: 10 MB.</summary>
        public const long DefaultMaxUploadBytes = 10485760;

        /// <summary>R2 S3-compatible host suffix. The account id is the host prefix.</summary>
        public const string EndpointHostSuffix = "r2.cloudflarestorage.com";

        /// <summary>S3 authentication region required by Cloudflare R2.</summary>
        public const string AuthenticationRegion = "auto";

        /// <summary>Generic failure text returned to callers. It never includes a provider detail or a credential.</summary>
        public const string OperationFailedMessage = "Object storage operation failed.";

        /// <summary>Prefix reserved for Development diagnostics objects.</summary>
        public const string DiagnosticsKeyPrefix = "diagnostics/";

        /// <summary>Default allowed upload extensions, without a leading dot.</summary>
        public static readonly string[] DefaultAllowedExtensions = ["pdf", "jpg", "jpeg", "png"];
    }
}
