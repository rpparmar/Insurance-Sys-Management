namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Why a row appears on the dashboard review list.
/// Due is a premium payment. Renewal remains for a row already classified that way.
/// Birthday and anniversary are customer occasions.
/// </summary>
public enum PremiumObligationKind
{
    /// <summary>
    /// A premium payment falls inside the upcoming window.
    /// </summary>
    Due = 0,

    /// <summary>
    /// The policy term renews inside the upcoming window.
    /// New policy rows use <see cref="Due"/> instead.
    /// </summary>
    Renewal = 1,

    /// <summary>
    /// The customer's birthday falls today or within the next 7 days.
    /// </summary>
    Birthday = 2,

    /// <summary>
    /// The customer's anniversary falls today or within the next 7 days.
    /// </summary>
    Anniversary = 3
}
