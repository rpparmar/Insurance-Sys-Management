using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application;

/// <summary>
/// Document-management settings bound from the Documents configuration section.
/// Size and extension limits stay on <see cref="ObjectStorageOptions"/>.
/// </summary>
public sealed class DocumentOptions
{
    /// <summary>Maximum files accepted in one upload request.</summary>
    public int MaxFilesPerRequest { get; set; } = DomainConstants.Documents.DefaultMaxFilesPerRequest;

    /// <summary>Maximum customer-level documents on one customer.</summary>
    public int MaxFilesPerCustomer { get; set; } = DomainConstants.Documents.DefaultMaxFilesPerCustomer;

    /// <summary>Maximum documents on one policy.</summary>
    public int MaxFilesPerPolicy { get; set; } = DomainConstants.Documents.DefaultMaxFilesPerPolicy;

    /// <summary>Maximum length of the display name.</summary>
    public int MaxDisplayNameLength { get; set; } = DomainConstants.Documents.DefaultMaxDisplayNameLength;

    /// <summary>When true, a soft delete also removes the object from storage.</summary>
    public bool DeleteObjectOnRemove { get; set; }

    /// <summary>Document types offered for customer-level uploads.</summary>
    public DocumentTypeOption[] CustomerDocumentTypes { get; set; } = CreateDefaultCustomerTypes();

    /// <summary>Document types offered for policy-level uploads.</summary>
    public DocumentTypeOption[] PolicyDocumentTypes { get; set; } = CreateDefaultPolicyTypes();

    /// <summary>Builds the default customer document type list.</summary>
    public static DocumentTypeOption[] CreateDefaultCustomerTypes() =>
        DomainConstants.Documents.DefaultCustomerDocumentTypes
            .Select(item => new DocumentTypeOption { Code = item.Code, Label = item.Label })
            .ToArray();

    /// <summary>Builds the default policy document type list.</summary>
    public static DocumentTypeOption[] CreateDefaultPolicyTypes() =>
        DomainConstants.Documents.DefaultPolicyDocumentTypes
            .Select(item => new DocumentTypeOption { Code = item.Code, Label = item.Label })
            .ToArray();
}

/// <summary>
/// One configured document type: a stored code and the label shown in the dropdown.
/// </summary>
public sealed class DocumentTypeOption
{
    /// <summary>Value stored in DocumentTypeCode.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Label shown in the UI.</summary>
    public string Label { get; set; } = string.Empty;
}
