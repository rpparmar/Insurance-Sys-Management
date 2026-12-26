using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Builds server-generated object keys. User-supplied file names and free text never enter a key.
    /// </summary>
    public static class StorageKeyBuilder
    {
        /// <summary>
        /// Builds a policy-document key: agency/{agencyId}/customer/{customerId}/policy/{policyId or none}/{guid}.{extension}.
        /// </summary>
        /// <param name="agencyId">Tenant agency id. Must be greater than 0.</param>
        /// <param name="customerId">Customer id. Must be greater than 0.</param>
        /// <param name="policyId">Policy id when the document belongs to a policy; otherwise null, which writes "none".</param>
        /// <param name="extension">File extension, with or without a leading dot.</param>
        /// <param name="allowedExtensions">Configured allowed extensions. When omitted, the default object-storage list is used.</param>
        /// <returns>The object key.</returns>
        public static string BuildPolicyDocumentKey(
            int agencyId,
            int customerId,
            int? policyId,
            string extension,
            IReadOnlyList<string>? allowedExtensions = null)
        {
            if (agencyId <= 0)
                throw new ArgumentOutOfRangeException(nameof(agencyId), "Agency id must be greater than 0.");

            if (customerId <= 0)
                throw new ArgumentOutOfRangeException(nameof(customerId), "Customer id must be greater than 0.");

            var normalizedExtension = NormalizeExtension(extension);
            var allowed = allowedExtensions ?? DomainConstants.ObjectStorage.DefaultAllowedExtensions;
            if (!IsAllowedExtension(normalizedExtension, allowed))
                throw new ArgumentException("The file extension is not allowed.", nameof(extension));

            var policySegment = policyId is > 0 ? policyId.Value.ToString() : "none";
            return $"agency/{agencyId}/customer/{customerId}/policy/{policySegment}/{Guid.NewGuid():N}.{normalizedExtension}";
        }

        private static string NormalizeExtension(string? extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return string.Empty;

            return extension.Trim().TrimStart('.').ToLowerInvariant();
        }

        /// <summary>
        /// True when the normalized extension is in <paramref name="allowedExtensions"/>.
        /// </summary>
        private static bool IsAllowedExtension(string normalizedExtension, IReadOnlyList<string> allowedExtensions)
        {
            if (string.IsNullOrEmpty(normalizedExtension) || allowedExtensions == null)
                return false;

            foreach (var allowed in allowedExtensions)
            {
                if (string.Equals(NormalizeExtension(allowed), normalizedExtension, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}
