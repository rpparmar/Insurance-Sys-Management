namespace InsuranceSys.Application.DTO;

/// <summary>
/// Values substituted into a reminder template. Dates are formatted as dd MMM yyyy.
/// </summary>
public sealed class MessageTemplateData
{
    /// <summary>Customer first name after one-line sanitizing.</summary>
    public string FirstName { get; init; } = string.Empty;

    /// <summary>Policy number after one-line sanitizing. Empty for birthday and anniversary.</summary>
    public string PolicyNumber { get; init; } = string.Empty;

    /// <summary>Due date, or the birthday or anniversary occurrence.</summary>
    public DateOnly DueDate { get; init; }
}
