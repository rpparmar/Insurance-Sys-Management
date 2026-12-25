using System.Text.Encodings.Web;
using System.Text.Json;

namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Grouped column chart for gross premium across the dashboard sales window.
/// </summary>
public sealed class SalesColumnChartViewModel
{
    private static readonly JsonSerializerOptions ClientJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Default
    };

    /// <summary>
    /// DOM id of the chart host. Also used to locate the JSON payload.
    /// </summary>
    public required string ElementId { get; init; }

    /// <summary>
    /// Card heading.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Period shown under the heading.
    /// </summary>
    public required string PeriodLabel { get; init; }

    /// <summary>
    /// Y-axis caption, for example premium in rupees.
    /// </summary>
    public required string ValueAxisTitle { get; init; }

    /// <summary>
    /// X-axis buckets, shared by every series.
    /// </summary>
    public IReadOnlyList<string> Categories { get; init; } = [];

    /// <summary>
    /// Column groups drawn for each category.
    /// </summary>
    public IReadOnlyList<SalesChartSeriesViewModel> Series { get; init; } = [];

    /// <summary>
    /// Serializes the chart contract consumed by the dashboard page script.
    /// HTML-sensitive characters are escaped so the payload can sit inside a script tag.
    /// </summary>
    public string ToClientJson()
    {
        var payload = new
        {
            elementId = ElementId,
            categories = Categories,
            series = Series.Select(series => new
            {
                name = series.Name,
                data = series.Values
            }),
            valueAxisTitle = ValueAxisTitle
        };

        return JsonSerializer.Serialize(payload, ClientJsonOptions);
    }

    /// <summary>
    /// Serializes the chart contract for a period change, including the card sub-heading.
    /// </summary>
    public object ToPeriodJson()
        => new
        {
            elementId = ElementId,
            periodLabel = PeriodLabel,
            categories = Categories,
            series = Series.Select(series => new
            {
                name = series.Name,
                data = series.Values
            }),
            valueAxisTitle = ValueAxisTitle
        };
}
