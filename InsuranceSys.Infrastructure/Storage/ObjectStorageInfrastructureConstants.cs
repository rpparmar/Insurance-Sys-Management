namespace InsuranceSys.Infrastructure.Storage
{
    /// <summary>
    /// Infrastructure strings for R2 uploads, signatures, and content checks.
    /// </summary>
    public static class ObjectStorageInfrastructureConstants
    {
        /// <summary>PDF leading bytes: %PDF.</summary>
        public static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46];

        /// <summary>JPEG leading bytes.</summary>
        public static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

        /// <summary>PNG leading bytes.</summary>
        public static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Fallback download name when sanitizing removes every character.</summary>
        public const string DefaultDownloadFileName = "download";

        /// <summary>S3 error code when a key is missing.</summary>
        public const string NoSuchKeyErrorCode = "NoSuchKey";

        /// <summary>S3 error code when metadata is missing.</summary>
        public const string NotFoundErrorCode = "NotFound";
    }
}
