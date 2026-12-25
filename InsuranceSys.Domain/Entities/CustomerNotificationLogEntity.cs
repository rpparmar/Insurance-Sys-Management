using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Domain.Entities;

/// <summary>
/// One reminder attempt for a customer, policy, channel, occasion, and date.
/// Birthday and anniversary rows store <see cref="PolicyId"/> as 0 so the unique key can see them.
/// </summary>
public class CustomerNotificationLogEntity
{
    /// <summary>Identity of this log row.</summary>
    public long CustomerNotificationLogId { get; set; }

    /// <summary>Customer the reminder was about.</summary>
    public int CustomerId { get; set; }

    /// <summary>
    /// Policy the reminder was about. Null is unused. Birthday and anniversary store 0.
    /// </summary>
    public int? PolicyId { get; set; }

    /// <summary>Email or SMS.</summary>
    public NotificationChannel Channel { get; set; }

    /// <summary>Due, birthday, or anniversary.</summary>
    public NotificationOccasion Occasion { get; set; }

    /// <summary>
    /// Due date for a policy reminder, or the birthday or anniversary occurrence in Kolkata local time.
    /// </summary>
    public DateOnly OccasionDate { get; set; }

    /// <summary>UTC time this attempt was recorded.</summary>
    public DateTime SentOnUtc { get; set; }

    /// <summary>Sent, failed, or skipped.</summary>
    public NotificationDeliveryStatus Status { get; set; }

    /// <summary>Short reason when the attempt was skipped or failed. Never a secret, message body, or phone number.</summary>
    public string? FailureReason { get; set; }

    /// <summary>Provider key used for this attempt. Null for email and older rows.</summary>
    public string? ProviderKey { get; set; }

    /// <summary>Provider message id when the provider returned one.</summary>
    public string? ProviderMessageId { get; set; }

    /// <summary>How many times this row has been attempted.</summary>
    public int AttemptCount { get; set; } = 1;

    /// <summary>True when a later automatic run may retry a failed attempt.</summary>
    public bool IsRetryable { get; set; }
}
