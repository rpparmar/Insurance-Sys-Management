namespace InsuranceSys.Application.DTO;

/// <summary>
/// Tenant row returned by the DocumentFile stored procedures.
/// </summary>
public sealed class DocumentFileRecord
{
    /// <summary>Identity of the document row.</summary>
    public int DocumentFileID { get; set; }

    /// <summary>Agency that owns the row.</summary>
    public int AgencyID { get; set; }

    /// <summary>Customer the document belongs to.</summary>
    public int CustomerID { get; set; }

    /// <summary>Policy id, or null for a customer-level document.</summary>
    public int? PolicyID { get; set; }

    /// <summary>Configured type code.</summary>
    public string DocumentTypeCode { get; set; } = string.Empty;

    /// <summary>Display label.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Original file name.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Object storage key. Never returned to the browser.</summary>
    public string ObjectKey { get; set; } = string.Empty;

    /// <summary>Stored content type.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Normalized extension.</summary>
    public string FileExtension { get; set; } = string.Empty;

    /// <summary>Size in bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>SHA-256 hex.</summary>
    public string Sha256 { get; set; } = string.Empty;

    /// <summary>Uploader user id.</summary>
    public int UploadedByUserId { get; set; }

    /// <summary>UTC upload time.</summary>
    public DateTime UploadedOn { get; set; }

    /// <summary>Policy number when joined.</summary>
    public string? PolicyNumber { get; set; }

    /// <summary>Insurance type name when joined.</summary>
    public string? InsuranceType { get; set; }
}
