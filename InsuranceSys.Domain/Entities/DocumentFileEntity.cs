using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities;

/// <summary>
/// Metadata for one customer-level or policy-level document stored in object storage.
/// The unused <c>CustomerDocuments</c> table is not mapped.
/// </summary>
public class DocumentFileEntity
{
    /// <summary>Identity of this document row.</summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int DocumentFileID { get; set; }

    /// <summary>Agency that owns the tenant row. Stamped from the AgencyId claim.</summary>
    public int AgencyID { get; set; }

    /// <summary>Customer the document belongs to.</summary>
    public int CustomerID { get; set; }

    /// <summary>Policy the document belongs to. Null means a customer-level document.</summary>
    public int? PolicyID { get; set; }

    /// <summary>Configured document type code.</summary>
    [MaxLength(50)]
    public string DocumentTypeCode { get; set; } = string.Empty;

    /// <summary>Label shown in the documents list.</summary>
    [MaxLength(150)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Original file name for display and download. Never used in the storage key.</summary>
    [MaxLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Server-generated object key from <c>StorageKeyBuilder</c>.</summary>
    [MaxLength(500)]
    public string ObjectKey { get; set; } = string.Empty;

    /// <summary>Stored content type.</summary>
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Normalized extension without a leading dot.</summary>
    [MaxLength(10)]
    public string FileExtension { get; set; } = string.Empty;

    /// <summary>Stored size in bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Lowercase SHA-256 hex of the uploaded content.</summary>
    [MaxLength(64)]
    public string Sha256 { get; set; } = string.Empty;

    /// <summary>AgencyUsers.UserId of the person who uploaded the file.</summary>
    public int UploadedByUserId { get; set; }

    /// <summary>UTC time the metadata row was inserted.</summary>
    public DateTime UploadedOn { get; set; }

    /// <summary>True when the document was removed from the list.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>UTC time of the soft delete.</summary>
    public DateTime? DeletedOn { get; set; }

    /// <summary>AgencyUsers.UserId of the person who removed the document.</summary>
    public int? DeletedByUserId { get; set; }
}
