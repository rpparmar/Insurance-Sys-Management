using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO;

/// <summary>One row on the dashboard review list. The raw customer id is not included.</summary>
public sealed class DashboardReminderRow
{
    /// <summary>1-based display number assigned while the list is built.</summary>
    public int SerialNumber { get; init; }

    /// <summary>Insurance type name. Blank for a birthday or anniversary.</summary>
    public string PolicyType { get; init; } = string.Empty;

    /// <summary>Customer given name.</summary>
    public string FirstName { get; init; } = string.Empty;

    /// <summary>Customer family name.</summary>
    public string LastName { get; init; } = string.Empty;

    /// <summary>Insurer name. Blank for a birthday or anniversary.</summary>
    public string InsurerName { get; init; } = string.Empty;

    /// <summary>Policy number. Blank for a birthday or anniversary.</summary>
    public string PolicyNumber { get; init; } = string.Empty;

    /// <summary>Due date, or the birthday or anniversary occurrence.</summary>
    public DateOnly PremiumDate { get; init; }

    /// <summary>Gross premium for a due policy. Null for a birthday or anniversary.</summary>
    public decimal? LastPremium { get; init; }

    /// <summary>Due, birthday, or anniversary.</summary>
    public NotificationOccasion Occasion { get; init; }

    /// <summary>Customer id encrypted with Cryptography.EncryptUtf16UrlSafe.</summary>
    public string EncryptedCustomerId { get; init; } = string.Empty;

    /// <summary>Policy id for a due row. Null for a birthday or anniversary.</summary>
    public int? PolicyId { get; init; }
}
