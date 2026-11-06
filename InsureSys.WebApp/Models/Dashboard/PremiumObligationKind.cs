namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Why a policy appears on the upcoming renewals list.
/// Due is a premium payment. Renewal is a policy term ending inside the window.
/// </summary>
public enum PremiumObligationKind
{
    /// <summary>
    /// A premium payment falls inside the upcoming window.
    /// </summary>
    Due = 0,

    /// <summary>
    /// The policy term renews inside the upcoming window.
    /// </summary>
    Renewal = 1
}
