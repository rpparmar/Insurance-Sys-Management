namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// One row on the dashboard review list.
/// Names stay separate so the grid can show them together without collapsing the source fields.
/// </summary>
public sealed class UpcomingRenewalRowViewModel
{
    /// <summary>
    /// 1-based display number. Assigned while the live list is built.
    /// </summary>
    public required int SerialNumber { get; init; }

    /// <summary>
    /// Insurance type, such as Motor or Health. Blank for a birthday or anniversary.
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
    /// Insurer company name. Blank for a birthday or anniversary.
    /// </summary>
    public required string InsurerName { get; init; }

    /// <summary>
    /// Policy number shown in the grid. Blank for a birthday or anniversary.
    /// </summary>
    public required string PolicyNumber { get; init; }

    /// <summary>
    /// Due date, or the birthday or anniversary occurrence.
    /// </summary>
    public required DateOnly PremiumDate { get; init; }

    /// <summary>
    /// Gross premium in Indian rupees. Null for a birthday or anniversary.
    /// </summary>
    public decimal? LastPremium { get; init; }

    /// <summary>
    /// Whether this row is a due premium, a renewal, a birthday, or an anniversary.
    /// </summary>
    public required PremiumObligationKind ObligationKind { get; init; }

    /// <summary>
    /// Customer id encrypted with Cryptography.EncryptUtf16UrlSafe. The raw id is not on this row.
    /// </summary>
    public required string EncryptedCustomerId { get; init; }

    /// <summary>
    /// Policy id for a due row. Null for a birthday or anniversary.
    /// </summary>
    public int? PolicyId { get; init; }
}
