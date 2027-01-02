namespace InsuranceSys.Application.DTO;

/// <summary>
/// Targeted customer update payload. Only field groups marked true are persisted.
/// Server-owned fields (LeadID, IsActive, IsDeleted, CreatedByUserId, CreatedOn, EncryptedCustomerId)
/// are never updated through this contract.
/// </summary>
public sealed record CustomerUpdateRequest
{
    public required int CustomerId { get; init; }
    public required int AgencyId { get; init; }

    public required string FirstName { get; init; }
    public string? LastName { get; init; }
    public DateTime? DOB { get; init; }
    public DateTime? AnniversaryDate { get; init; }
    public string? Gender { get; init; }

    public bool UpdateContacts { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? AddressLine1 { get; init; }
    public string? AddressLine2 { get; init; }
    public string? Country { get; init; }
    public string? State { get; init; }
    public string? City { get; init; }
    public string? ZipCode { get; init; }

    public bool UpdateReminderPreferences { get; init; }
    public bool SmsReminderEnabled { get; init; }
    public bool EmailReminderEnabled { get; init; }
    public bool WhatsAppReminderEnabled { get; init; }

    public bool HasAssignmentChange { get; init; }
    public int? OriginalAssignedTo { get; init; }
    public int? NewAssignedTo { get; init; }
}
