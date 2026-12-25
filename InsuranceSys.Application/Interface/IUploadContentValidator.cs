namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Checks upload length, extension, and leading bytes. Does not trust the browser content type.
    /// </summary>
    public interface IUploadContentValidator
    {
        /// <summary>
        /// Validates <paramref name="fileName"/>, <paramref name="length"/>, and the leading bytes of <paramref name="content"/>.
        /// Resets the stream position afterwards when the stream can seek.
        /// </summary>
        /// <param name="fileName">Original file name, used only to read the extension.</param>
        /// <param name="length">Declared content length in bytes.</param>
        /// <param name="content">Readable content stream.</param>
        UploadContentValidationResult Validate(string fileName, long length, Stream content);
    }
}
