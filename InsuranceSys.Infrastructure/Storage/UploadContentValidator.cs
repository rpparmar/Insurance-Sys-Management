using InsuranceSys.Application;
using InsuranceSys.Application.Interface;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Storage
{
    /// <summary>
    /// Validates upload length, extension, and file signatures. Does not trust the browser content type.
    /// </summary>
    public sealed class UploadContentValidator : IUploadContentValidator
    {
        #region Fields & Constants

        private readonly ObjectStorageOptions _options;

        #endregion

        #region Constructor

        /// <summary>Creates the validator from the configured size and extension limits.</summary>
        public UploadContentValidator(IOptions<ObjectStorageOptions> options)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public UploadContentValidationResult Validate(string fileName, long length, Stream content)
        {
            if (content == null)
                return UploadContentValidationResult.Failed("The upload content is missing.");

            if (!content.CanSeek)
                return UploadContentValidationResult.Failed("The upload stream must be seekable.");

            var originalPosition = content.Position;
            try
            {
                if (length <= 0)
                    return UploadContentValidationResult.Failed("The upload is empty.");

                if (length > _options.MaxUploadBytes)
                    return UploadContentValidationResult.Failed("The upload exceeds the maximum allowed size.");

                var extension = NormalizeExtension(Path.GetExtension(fileName ?? string.Empty));
                if (!IsAllowedExtension(extension))
                    return UploadContentValidationResult.Failed("The file extension is not allowed.");

                if (!LeadingBytesMatch(content, extension))
                    return UploadContentValidationResult.Failed("The file content does not match the extension.");

                return UploadContentValidationResult.Passed();
            }
            finally
            {
                content.Position = originalPosition;
            }
        }

        #endregion

        #region Private Helpers

        private bool IsAllowedExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension) || _options.AllowedExtensions == null)
                return false;

            foreach (var allowed in _options.AllowedExtensions)
            {
                if (string.Equals(NormalizeExtension(allowed), extension, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static bool LeadingBytesMatch(Stream content, string extension)
        {
            var signature = extension switch
            {
                "pdf" => ObjectStorageInfrastructureConstants.PdfSignature,
                "jpg" or "jpeg" => ObjectStorageInfrastructureConstants.JpegSignature,
                "png" => ObjectStorageInfrastructureConstants.PngSignature,
                _ => null
            };

            if (signature == null)
                return false;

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

        #endregion
    }
}
