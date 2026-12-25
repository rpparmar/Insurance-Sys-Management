using System.Globalization;
using InsuranceSys.Application;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Fails startup when a Messaging value is outside the allowed range.
/// </summary>
public sealed class MessagingOptionsValidator : IValidateOptions<MessagingOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, MessagingOptions options)
    {
        if (options == null)
            return ValidateOptionsResult.Fail("Messaging settings are missing.");

        if (string.IsNullOrWhiteSpace(options.DefaultCountryCode)
            || options.DefaultCountryCode.Any(character => !char.IsDigit(character)))
        {
            return ValidateOptionsResult.Fail("Messaging:DefaultCountryCode must be digits.");
        }

        var autoSend = options.AutoSend ?? new MessagingAutoSendOptions();
        if (!TryParseTime(autoSend.RunAtLocalTime, out _))
            return ValidateOptionsResult.Fail("Messaging:AutoSend:RunAtLocalTime must be HH:mm.");
        if (!TryParseTime(autoSend.SendWindowStart, out var start))
            return ValidateOptionsResult.Fail("Messaging:AutoSend:SendWindowStart must be HH:mm.");
        if (!TryParseTime(autoSend.SendWindowEnd, out var end))
            return ValidateOptionsResult.Fail("Messaging:AutoSend:SendWindowEnd must be HH:mm.");
        if (end <= start)
            return ValidateOptionsResult.Fail("Messaging:AutoSend:SendWindowEnd must be after SendWindowStart.");
        if (autoSend.MaxMessagesPerAgencyPerRun is < 1 or > 5000)
            return ValidateOptionsResult.Fail("Messaging:AutoSend:MaxMessagesPerAgencyPerRun must be between 1 and 5000.");
        if (autoSend.DelayBetweenMessagesMs is < 0 or > 10000)
            return ValidateOptionsResult.Fail("Messaging:AutoSend:DelayBetweenMessagesMs must be between 0 and 10000.");
        if (autoSend.MaxAttempts is < 1 or > 10)
            return ValidateOptionsResult.Fail("Messaging:AutoSend:MaxAttempts must be between 1 and 10.");
        if (autoSend.MaxParallelAgencies is < 1 or > 8)
            return ValidateOptionsResult.Fail("Messaging:AutoSend:MaxParallelAgencies must be between 1 and 8.");

        return ValidateOptionsResult.Success;
    }

    private static bool TryParseTime(string? value, out TimeOnly time)
        => TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
}
