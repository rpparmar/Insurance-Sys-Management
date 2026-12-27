using InsuranceSys.Application;
using InsuranceSys.Domain;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Storage;

/// <summary>
/// Fails startup when a Documents limit or type list is missing or out of range.
/// </summary>
public sealed class DocumentOptionsValidator : IValidateOptions<DocumentOptions>
{
    /// <summary>
    /// Validates bound document options.
    /// </summary>
    public ValidateOptionsResult Validate(string? name, DocumentOptions options)
    {
        if (options == null)
            return ValidateOptionsResult.Fail("Documents configuration is missing.");

        var failures = new List<string>();

        if (options.MaxFilesPerRequest <= 0)
            failures.Add("Documents:MaxFilesPerRequest must be greater than 0.");

        if (options.MaxFilesPerCustomer <= 0)
            failures.Add("Documents:MaxFilesPerCustomer must be greater than 0.");

        if (options.MaxFilesPerPolicy <= 0)
            failures.Add("Documents:MaxFilesPerPolicy must be greater than 0.");

        if (options.MaxDisplayNameLength <= 0 || options.MaxDisplayNameLength > Constants.Documents.DefaultMaxDisplayNameLength)
            failures.Add("Documents:MaxDisplayNameLength must be between 1 and 150.");

        ValidateTypes(failures, options.CustomerDocumentTypes, "Documents:CustomerDocumentTypes");
        ValidateTypes(failures, options.PolicyDocumentTypes, "Documents:PolicyDocumentTypes");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void ValidateTypes(List<string> failures, DocumentTypeOption[]? types, string keyName)
    {
        if (types == null || types.Length == 0)
        {
            failures.Add($"{keyName} is missing.");
            return;
        }

        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var type in types)
        {
            if (type == null || string.IsNullOrWhiteSpace(type.Code) || string.IsNullOrWhiteSpace(type.Label))
            {
                failures.Add($"{keyName} contains an entry without a Code and Label.");
                continue;
            }

            if (type.Code.Trim().Length > 50)
                failures.Add($"{keyName} contains a Code longer than 50 characters.");

            if (!codes.Add(type.Code.Trim()))
                failures.Add($"{keyName} contains a duplicate Code.");
        }
    }
}
