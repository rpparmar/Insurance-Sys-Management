using System.Globalization;

namespace InsuranceSys.Application;

/// <summary>
/// Plain-text reminder copy. The dashboard does not accept message text from the request.
/// </summary>
public static class CustomerReminderTemplates
{
    /// <summary>Subject for a policy due reminder.</summary>
    public const string RenewalSubject = "Policy renewal reminder";

    /// <summary>Subject for a birthday reminder.</summary>
    public const string BirthdaySubject = "Happy birthday";

    /// <summary>Subject for an anniversary reminder.</summary>
    public const string AnniversarySubject = "Happy anniversary";

    /// <summary>Toast text when a Sent log row already exists and nothing new is sent.</summary>
    public const string AlreadySentMessage = "Reminder already sent.";

    /// <summary>
    /// Body for a policy due reminder. Includes the customer's first name, policy number, and due date.
    /// </summary>
    public static string RenewalBody(string firstName, string policyNumber, DateOnly dueDate)
    {
        var when = dueDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
        return $"Hello {firstName}, your policy {policyNumber} is due on {when}.";
    }

    /// <summary>Body for a birthday reminder. Includes the customer's first name.</summary>
    public static string BirthdayBody(string firstName)
        => $"Hello {firstName}, happy birthday.";

    /// <summary>Body for an anniversary reminder. Includes the customer's first name.</summary>
    public static string AnniversaryBody(string firstName)
        => $"Hello {firstName}, happy anniversary.";
}
