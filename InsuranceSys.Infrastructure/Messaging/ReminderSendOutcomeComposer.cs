using InsuranceSys.Application;
using InsuranceSys.Application.DTO;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>Turns the two channel results into the toast the review page shows.</summary>
internal static class ReminderSendOutcomeComposer
{
    /// <summary>Builds the success, already-sent, or blocked message for one click.</summary>
    public static ReminderSendOutcome Compose(
        ReminderChannelAttempt email,
        ReminderChannelAttempt sms,
        ReminderChannelAttempt? whatsApp = null)
    {
        var attempts = new List<ReminderChannelAttempt> { email, sms };
        if (whatsApp != null)
            attempts.Add(whatsApp);
        if (attempts.Any(attempt => attempt.Disposition == ReminderChannelDisposition.Sent))
            return Sent(attempts);

        if (attempts.Any(attempt => attempt.Disposition == ReminderChannelDisposition.AlreadySent)
            && attempts.All(attempt => attempt.Disposition is ReminderChannelDisposition.AlreadySent or ReminderChannelDisposition.Skipped))
        {
            return new ReminderSendOutcome
            {
                AlreadySent = true,
                Message = CustomerReminderTemplates.AlreadySentMessage
            };
        }

        if (attempts.All(attempt => attempt.Disposition == ReminderChannelDisposition.Skipped))
        {
            return new ReminderSendOutcome
            {
                Message = "No reminder was sent. " + string.Join(" ", attempts.Select(FormatSkip))
            };
        }

        var parts = attempts
            .Select(DescribeFailure)
            .Where(part => part != null);
        return new ReminderSendOutcome
        {
            Message = "The reminder could not be sent. " + string.Join(" ", parts)
        };
    }

    private static ReminderSendOutcome Sent(IReadOnlyList<ReminderChannelAttempt> attempts)
    {
        var sentBy = string.Join(" and ", attempts
            .Where(attempt => attempt.Disposition == ReminderChannelDisposition.Sent)
            .Select(attempt => attempt.Label));
        var message = $"Reminder sent by {sentBy}.";

        foreach (var skipped in attempts.Where(attempt => attempt.Disposition == ReminderChannelDisposition.Skipped))
            message += $" {Capitalize(skipped.Label)} was skipped: {skipped.Detail}";

        foreach (var failed in attempts.Where(attempt => attempt.Disposition == ReminderChannelDisposition.Failed))
            message += $" {Capitalize(failed.Label)} could not be sent.";

        return new ReminderSendOutcome
        {
            Success = true,
            Message = message.Trim()
        };
    }

    private static string? DescribeFailure(ReminderChannelAttempt attempt)
    {
        return attempt.Disposition switch
        {
            ReminderChannelDisposition.Skipped => FormatSkip(attempt),
            ReminderChannelDisposition.Failed => $"{Capitalize(attempt.Label)} could not be sent.",
            _ => null
        };
    }

    private static string FormatSkip(ReminderChannelAttempt attempt)
        => $"{Capitalize(attempt.Label)}: {attempt.Detail}";

    private static string Capitalize(string label)
        => label.Length == 0 ? label : char.ToUpperInvariant(label[0]) + label[1..];
}

/// <summary>What happened to one channel on this click.</summary>
internal enum ReminderChannelDisposition
{
    /// <summary>The gateway accepted the message on this click.</summary>
    Sent,

    /// <summary>The gateway did not accept the message.</summary>
    Failed,

    /// <summary>The switch was off or the address was missing.</summary>
    Skipped,

    /// <summary>A Sent log row already existed, so the gateway was not called.</summary>
    AlreadySent
}

/// <summary>One channel's result, with the short reason shown when it was skipped.</summary>
internal sealed record ReminderChannelAttempt(string Label, ReminderChannelDisposition Disposition, string? Detail);
