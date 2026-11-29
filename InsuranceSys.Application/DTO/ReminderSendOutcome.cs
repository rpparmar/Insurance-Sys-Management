namespace InsuranceSys.Application.DTO;

/// <summary>Toast payload for one Send reminder click.</summary>
public sealed class ReminderSendOutcome
{
    /// <summary>True when at least one channel was sent on this click.</summary>
    public bool Success { get; init; }

    /// <summary>True when nothing new was sent because a Sent log row already exists.</summary>
    public bool AlreadySent { get; init; }

    /// <summary>Text the page shows with toastr.</summary>
    public string Message { get; init; } = string.Empty;
}
