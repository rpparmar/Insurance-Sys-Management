namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Safe log helpers. Phone numbers keep only the last four digits.
/// </summary>
internal static class MessagingLog
{
    /// <summary>Returns **** plus the last four digits, or **** when the value is shorter.</summary>
    public static string MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return "****";

        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 4)
            return "****";

        return "****" + digits[^4..];
    }
}
