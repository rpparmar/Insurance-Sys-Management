using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO;

/// <summary>
/// One due policy, birthday, or anniversary that falls in the dashboard review window.
/// </summary>
public sealed class ReminderCandidate
{
    /// <summary>Customer the reminder is about.</summary>
    public int CustomerId { get; init; }

    /// <summary>Policy id for a due reminder. Null for birthday and anniversary.</summary>
    public int? PolicyId { get; init; }

    /// <summary>Due, birthday, or anniversary.</summary>
    public NotificationOccasion Occasion { get; init; }

    /// <summary>Due date or the upcoming birthday or anniversary occurrence.</summary>
    public DateOnly OccasionDate { get; init; }

    /// <summary>Customer first name.</summary>
    public string FirstName { get; init; } = string.Empty;

    /// <summary>Customer last name.</summary>
    public string LastName { get; init; } = string.Empty;

    /// <summary>Insurance type name for a due row.</summary>
    public string PolicyType { get; init; } = string.Empty;

    /// <summary>Insurer name for a due row.</summary>
    public string InsurerName { get; init; } = string.Empty;

    /// <summary>Policy number for a due row.</summary>
    public string PolicyNumber { get; init; } = string.Empty;

    /// <summary>Gross premium for a due row.</summary>
    public decimal? LastPremium { get; init; }
}
