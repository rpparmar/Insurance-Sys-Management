using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Full-width upcoming renewals card on the executive dashboard.
/// </summary>
public sealed class UpcomingRenewalsWidgetViewModel
{
    private static readonly JsonSerializerOptions ClientJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Default
    };

    /// <summary>
    /// DOM id of the KTDatatable host. Also used to locate the JSON payload and toolbar controls.
    /// </summary>
    public required string ElementId { get; init; }

    /// <summary>
    /// Card heading.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Supporting line under the heading.
    /// </summary>
    public required string Subtitle { get; init; }

    /// <summary>
    /// Rows rendered by the datatable. Empty when nothing falls in the window.
    /// </summary>
    public IReadOnlyList<UpcomingRenewalRowViewModel> Items { get; init; } = [];

    /// <summary>
    /// Serializes the row contract consumed by the dashboard page script.
    /// HTML-sensitive characters are escaped so the payload can sit inside a script tag.
    /// </summary>
    public string ToClientJson()
    {
        var payload = new
        {
            elementId = ElementId,
            items = Items.Select(ToClientRow)
        };

        return JsonSerializer.Serialize(payload, ClientJsonOptions);
    }

    /// <summary>
    /// Client fields for one row. The policy id is included only for a due row, and the raw customer id is never included.
    /// </summary>
    private static Dictionary<string, object?> ToClientRow(UpcomingRenewalRowViewModel row)
    {
        var client = new Dictionary<string, object?>
        {
            ["serialNumber"] = row.SerialNumber,
            ["policyType"] = row.PolicyType,
            ["firstName"] = row.FirstName,
            ["lastName"] = row.LastName,
            ["insurerName"] = row.InsurerName,
            ["policyNumber"] = row.PolicyNumber,
            ["premiumDate"] = row.PremiumDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["lastPremium"] = row.LastPremium,
            ["obligationKind"] = row.ObligationKind.ToString(),
            ["occasion"] = row.ObligationKind.ToString(),
            ["encryptedCustomerId"] = row.EncryptedCustomerId
        };

        if (row.ObligationKind == PremiumObligationKind.Due && row.PolicyId.HasValue)
            client["policyId"] = row.PolicyId.Value;

        return client;
    }
}
