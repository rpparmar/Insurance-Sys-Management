using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application.Constants
{
    /// <summary>
    /// Application aliases for object-storage configuration keys, defaults, and safe messages.
    /// Numeric defaults and the extension list live on <see cref="DomainConstants.ObjectStorage"/>.
    /// </summary>
    public static class ObjectStorageConstants
    {
        /// <summary>Configuration section that holds object-storage settings.</summary>
        public const string SectionName = DomainConstants.ObjectStorage.SectionName;

        /// <summary>Default lifetime of a pre-signed download URL, in minutes.</summary>
        public const int DefaultPresignedUrlMinutes = DomainConstants.ObjectStorage.DefaultPresignedUrlMinutes;

        /// <summary>Longest lifetime a pre-signed download URL may have, in minutes.</summary>
        public const int MaxPresignedUrlMinutes = DomainConstants.ObjectStorage.MaxPresignedUrlMinutes;

        /// <summary>Shortest lifetime a pre-signed download URL may have, in minutes.</summary>
        public const int MinPresignedUrlMinutes = DomainConstants.ObjectStorage.MinPresignedUrlMinutes;

        /// <summary>Default maximum upload size: 10 MB.</summary>
        public const long DefaultMaxUploadBytes = DomainConstants.ObjectStorage.DefaultMaxUploadBytes;

        /// <summary>R2 S3-compatible host suffix. The account id is the host prefix.</summary>
        public const string EndpointHostSuffix = DomainConstants.ObjectStorage.EndpointHostSuffix;

        /// <summary>S3 authentication region required by Cloudflare R2.</summary>
        public const string AuthenticationRegion = DomainConstants.ObjectStorage.AuthenticationRegion;

        /// <summary>Generic failure text returned to callers. It never includes a provider detail or a credential.</summary>
        public const string OperationFailedMessage = DomainConstants.ObjectStorage.OperationFailedMessage;

        /// <summary>Prefix reserved for Development diagnostics objects.</summary>
        public const string DiagnosticsKeyPrefix = DomainConstants.ObjectStorage.DiagnosticsKeyPrefix;

        /// <summary>Default allowed upload extensions, without a leading dot.</summary>
        public static readonly string[] DefaultAllowedExtensions = DomainConstants.ObjectStorage.DefaultAllowedExtensions;
    }
}
