namespace InsuranceSys.Application.DTO;

/// <summary>
/// One document row returned to the documents list. Identifiers are encrypted tokens.
/// </summary>
public sealed class DocumentFileDto
{
    /// <summary>Encrypted document token used by download and delete.</summary>
    public string DocumentToken { get; set; } = string.Empty;

    /// <summary>Encrypted customer token.</summary>
    public string CustomerToken { get; set; } = string.Empty;

    /// <summary>Encrypted policy token. Empty for a customer-level document.</summary>
    public string PolicyToken { get; set; } = string.Empty;

    /// <summary>Configured type code.</summary>
    public string DocumentTypeCode { get; set; } = string.Empty;

    /// <summary>Configured type label, or the code when the type is no longer listed.</summary>
    public string DocumentTypeLabel { get; set; } = string.Empty;

    /// <summary>Label shown in the list.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Original file name for display.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Size in bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>UTC upload time.</summary>
    public DateTime UploadedOn { get; set; }

    /// <summary>Display name of the uploader.</summary>
    public string UploadedByName { get; set; } = string.Empty;

    /// <summary>Policy number when this is a policy document.</summary>
    public string? PolicyNumber { get; set; }

    /// <summary>Insurance type name when this is a policy document.</summary>
    public string? InsuranceType { get; set; }
}

/// <summary>
/// Outcome of one file in a multi-file upload.
/// </summary>
public sealed class DocumentUploadItemResult
{
    /// <summary>Original file name of this item.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>True when the file was stored and the metadata row was written.</summary>
    public bool Success { get; set; }

    /// <summary>Friendly reason when <see cref="Success"/> is false.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>The stored document when the upload succeeded.</summary>
    public DocumentFileDto? Document { get; set; }
}

/// <summary>
/// Result of a multi-file upload request.
/// </summary>
public sealed class DocumentUploadResult
{
    /// <summary>True when every file succeeded.</summary>
    public bool Success { get; set; }

    /// <summary>Request-level message when the whole request is rejected.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Per-file outcomes.</summary>
    public IReadOnlyList<DocumentUploadItemResult> Files { get; set; } = [];
}

/// <summary>
/// One file submitted for upload. The stream must be seekable.
/// </summary>
public sealed class DocumentUploadItem
{
    /// <summary>Configured document type code.</summary>
    public string DocumentTypeCode { get; set; } = string.Empty;

    /// <summary>Label typed by the user. Empty uses the original file name without the extension.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Original file name from the browser.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Declared content length.</summary>
    public long Length { get; set; }

    /// <summary>Seekable content stream.</summary>
    public Stream Content { get; set; } = Stream.Null;
}

/// <summary>
/// Caller identity used by document use cases. Taken from claims, never from the request body.
/// </summary>
public sealed class DocumentActor
{
    /// <summary>AgencyId claim.</summary>
    public int AgencyId { get; init; }

    /// <summary>NameIdentifier claim.</summary>
    public int UserId { get; init; }

    /// <summary>True when the signed-in role is AgencyAdmin.</summary>
    public bool IsAgencyAdmin { get; init; }

    /// <summary>True when the signed-in role is Agent.</summary>
    public bool IsAgent { get; init; }
}
