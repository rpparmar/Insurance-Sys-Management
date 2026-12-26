namespace InsuranceSys.Application
{
    /// <summary>
    /// Outcome of an upload content check. <see cref="Reason"/> is empty when <see cref="Success"/> is true.
    /// </summary>
    public sealed class UploadContentValidationResult
    {
        /// <summary>True when length, extension, and leading bytes are acceptable.</summary>
        public bool Success { get; private init; }

        /// <summary>Short failure reason. Empty on success. Never includes file content.</summary>
        public string Reason { get; private init; } = string.Empty;

        /// <summary>A passing validation.</summary>
        public static UploadContentValidationResult Passed() => new() { Success = true };

        /// <summary>A failed validation with a short reason.</summary>
        /// <param name="reason">Why the upload was rejected.</param>
        public static UploadContentValidationResult Failed(string reason) => new()
        {
            Success = false,
            Reason = reason
        };
    }
}
