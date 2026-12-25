namespace InsuranceSys.Application;

/// <summary>
/// Non-secret messaging settings bound from the Messaging configuration section.
/// </summary>
public sealed class MessagingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Messaging";

    /// <summary>Country code prepended when a provider needs an international number.</summary>
    public string DefaultCountryCode { get; set; } = "91";

    /// <summary>Automatic daily sending. Both this flag and the agency switch default off.</summary>
    public MessagingAutoSendOptions AutoSend { get; set; } = new();
}

/// <summary>
/// Automatic reminder run settings. Nothing is sent while <see cref="Enabled"/> is false.
/// </summary>
public sealed class MessagingAutoSendOptions
{
    /// <summary>Host-level gate. Default false so existing deployments send nothing automatically.</summary>
    public bool Enabled { get; set; }

    /// <summary>Kolkata local time when a run may start, HH:mm.</summary>
    public string RunAtLocalTime { get; set; } = "09:30";

    /// <summary>Kolkata local time when sending may begin, HH:mm.</summary>
    public string SendWindowStart { get; set; } = "09:00";

    /// <summary>Kolkata local time when sending must stop, HH:mm.</summary>
    public string SendWindowEnd { get; set; } = "20:00";

    /// <summary>Maximum messages one agency may send in one run.</summary>
    public int MaxMessagesPerAgencyPerRun { get; set; } = 500;

    /// <summary>Pause between messages in milliseconds.</summary>
    public int DelayBetweenMessagesMs { get; set; } = 200;

    /// <summary>Maximum automatic attempts for a retryable failure.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>How many agencies may be processed at once.</summary>
    public int MaxParallelAgencies { get; set; } = 2;
}
