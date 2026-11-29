namespace InsuranceSys.Domain.Enums;

/// <summary>
/// Why a reminder was sent. Renewal rows on the dashboard stay a display filter only.
/// </summary>
public enum NotificationOccasion
{
    /// <summary>A policy premium is due.</summary>
    Due = 0,

    /// <summary>The customer's birthday falls in the review window.</summary>
    Birthday = 1,

    /// <summary>The customer's anniversary falls in the review window.</summary>
    Anniversary = 2
}
