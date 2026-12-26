using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Storage
{
    /// <summary>
    /// Fails startup when a required ObjectStorage key is missing or a lifetime is out of range.
    /// Messages name the key and never include a value.
    /// </summary>
    public sealed class ObjectStorageOptionsValidator : IValidateOptions<ObjectStorageOptions>
    {
        /// <summary>
        /// Validates bound object-storage options.
        /// </summary>
        public ValidateOptionsResult Validate(string? name, ObjectStorageOptions options)
        {
            if (options == null)
                return ValidateOptionsResult.Fail("ObjectStorage configuration is missing.");

            var failures = new List<string>();

            AddIfMissing(failures, options.AccountId, "ObjectStorage:AccountId");
            AddIfMissing(failures, options.BucketName, "ObjectStorage:BucketName");
            AddIfMissing(failures, options.AccessKeyId, "ObjectStorage:AccessKeyId");
            AddIfMissing(failures, options.SecretAccessKey, "ObjectStorage:SecretAccessKey");

            if (options.PresignedUrlMinutes < ObjectStorageConstants.MinPresignedUrlMinutes
                || options.PresignedUrlMinutes > ObjectStorageConstants.MaxPresignedUrlMinutes)
            {
                failures.Add("ObjectStorage:PresignedUrlMinutes must be between 1 and 15.");
            }

            if (options.MaxUploadBytes <= 0)
                failures.Add("ObjectStorage:MaxUploadBytes must be greater than 0.");

            if (options.AllowedExtensions == null || options.AllowedExtensions.Length == 0)
            {
                failures.Add("ObjectStorage:AllowedExtensions is missing.");
            }
            else
            {
                foreach (var extension in options.AllowedExtensions)
                {
                    if (!ObjectStorageInfrastructureConstants.HasSignatureRule(extension))
                    {
                        var named = string.IsNullOrWhiteSpace(extension) ? "(empty)" : extension.Trim();
                        failures.Add($"ObjectStorage:AllowedExtensions contains '{named}', which has no signature rule.");
                    }
                }
            }

            return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures);
        }

        private static void AddIfMissing(List<string> failures, string? value, string keyName)
        {
            if (string.IsNullOrWhiteSpace(value))
                failures.Add($"{keyName} is missing.");
        }
    }
}
