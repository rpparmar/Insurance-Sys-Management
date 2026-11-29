namespace InsuranceSys.Domain.Enums;

/// <summary>
/// Outcome stored for one reminder attempt. A Sent row blocks a second send for the same key.
/// </summary>
public enum NotificationDeliveryStatus
{
    /// <summary>The gateway accepted the message.</summary>
    Sent = 0,

    /// <summary>The gateway was called and did not accept the message, or it is not configured.</summary>
    Failed = 1,

    /// <summary>The channel switch was off or the customer had no usable address. The gateway was not called.</summary>
    Skipped = 2
}
