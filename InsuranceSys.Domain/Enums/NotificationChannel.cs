namespace InsuranceSys.Domain.Enums;

/// <summary>
/// Channel used for one customer reminder attempt.
/// </summary>
public enum NotificationChannel
{
    /// <summary>Plain-text email.</summary>
    Email = 0,

    /// <summary>Plain-text SMS.</summary>
    Sms = 1
}
