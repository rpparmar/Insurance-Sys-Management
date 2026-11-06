namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// One named series on a dashboard sales column chart.
/// </summary>
public sealed class SalesChartSeriesViewModel
{
    /// <summary>
    /// Legend label, such as an insurance type or company name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Premium amounts aligned with the chart categories.
    /// </summary>
    public IReadOnlyList<decimal> Values { get; init; } = [];
}
