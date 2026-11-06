namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// One policy on the upcoming renewals list.
/// Names stay separate so the grid can show them together without collapsing the source fields.
/// </summary>
public sealed class UpcomingRenewalRowViewModel
{
    /// <summary>
    /// 1-based display number. Assigned by the sample factory, not stored as a business key.
    /// </summary>
    public required int SerialNumber { get; init; }

    /// <summary>
    /// Insurance type, such as Motor, Health, Life, or Personal Accident.
    /// </summary>
    public required string PolicyType { get; init; }

    /// <summary>
    /// Customer given name.
    /// </summary>
    public required string FirstName { get; init; }

    /// <summary>
    /// Customer family name.
    /// </summary>
    public required string LastName { get; init; }

    /// <summary>
    /// Insurer company name.
    /// </summary>
    public required string InsurerName { get; init; }

    /// <summary>
    /// Policy number shown in the grid.
    /// </summary>
    public required string PolicyNumber { get; init; }

    /// <summary>
    /// Date the premium is due or the policy renews.
    /// </summary>
    public required DateOnly PremiumDate { get; init; }

    /// <summary>
    /// Last premium amount in Indian rupees.
    /// </summary>
    public required decimal LastPremium { get; init; }

    /// <summary>
    /// Whether this row is a due premium or a renewal.
    /// </summary>
    public required PremiumObligationKind ObligationKind { get; init; }
}
