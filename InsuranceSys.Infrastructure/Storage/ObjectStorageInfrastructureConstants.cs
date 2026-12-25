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

        /// <summary>WEBP container leading bytes: RIFF.</summary>
        public static readonly byte[] WebpRiffSignature = [0x52, 0x49, 0x46, 0x46];

        /// <summary>WEBP format marker at offset 8.</summary>
        public static readonly byte[] WebpFormatSignature = [0x57, 0x45, 0x42, 0x50];

        /// <summary>ZIP leading bytes used by docx and xlsx: 50 4B 03 04.</summary>
        public static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

        /// <summary>OLE compound-file leading bytes used by doc and xls: D0 CF 11 E0.</summary>
        public static readonly byte[] OleSignature = [0xD0, 0xCF, 0x11, 0xE0];

        /// <summary>Fallback download name when sanitizing removes every character.</summary>
        public const string DefaultDownloadFileName = "download";

        /// <summary>S3 error code when a key is missing.</summary>
        public const string NoSuchKeyErrorCode = "NoSuchKey";

        /// <summary>S3 error code when metadata is missing.</summary>
        public const string NotFoundErrorCode = "NotFound";

        /// <summary>
        /// True when <paramref name="extension"/> has a signature rule in this table.
        /// </summary>
        /// <param name="extension">Extension without a leading dot.</param>
        public static bool HasSignatureRule(string? extension)
        {
            var normalized = NormalizeExtension(extension);
            return normalized is "pdf" or "jpg" or "jpeg" or "png" or "webp" or "docx" or "xlsx" or "doc" or "xls";
        }

        /// <summary>
        /// True when the leading bytes of <paramref name="content"/> match the signature for <paramref name="extension"/>.
        /// </summary>
        public static bool LeadingBytesMatch(Stream content, string extension)
        {
            var normalized = NormalizeExtension(extension);
            return normalized switch
            {
                "pdf" => StartsWith(content, PdfSignature),
                "jpg" or "jpeg" => StartsWith(content, JpegSignature),
                "png" => StartsWith(content, PngSignature),
                "webp" => WebpMatches(content),
                "docx" or "xlsx" => StartsWith(content, ZipSignature),
                "doc" or "xls" => StartsWith(content, OleSignature),
                _ => false
            };
        }

        private static bool WebpMatches(Stream content)
        {
            Span<byte> buffer = stackalloc byte[12];
            var read = content.Read(buffer);
            if (read < 12)
                return false;

            return buffer[..4].SequenceEqual(WebpRiffSignature)
                && buffer.Slice(8, 4).SequenceEqual(WebpFormatSignature);
        }

        private static bool StartsWith(Stream content, byte[] signature)
        {
            Span<byte> buffer = stackalloc byte[signature.Length];
            var read = content.Read(buffer);
            if (read < signature.Length)
                return false;

            return buffer.SequenceEqual(signature);
        }

        private static string NormalizeExtension(string? extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return string.Empty;

            return extension.Trim().TrimStart('.').ToLowerInvariant();
        }
    }
}
