using System.Net.Mail;

namespace InsuranceSys.Application;

/// <summary>
/// Address checks for a reminder channel. Does not format a number for a log line.
/// </summary>
public static class ReminderAddressRules
{
    /// <summary>
    /// Returns the 10-digit mobile number, or null when the stored phone is not a 10-digit number.
    /// A leading 91 or 0 is removed when the remaining digits are 10 long.
    /// </summary>
    public static string? NormalizeTenDigitPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
            digits = digits[2..];
        else if (digits.Length == 11 && digits.StartsWith('0'))
            digits = digits[1..];

        return digits.Length == 10 ? digits : null;
    }

    /// <summary>True when the value is a single email address the gateway can accept.</summary>
    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var trimmed = email.Trim();
        if (trimmed.Length > 256 || trimmed.Contains(' ') || trimmed.Contains('\r') || trimmed.Contains('\n'))
            return false;

        try
        {
            var parsed = new MailAddress(trimmed);
            return parsed.Address.Equals(trimmed, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
