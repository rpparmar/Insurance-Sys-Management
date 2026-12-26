using System.Globalization;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;

namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Page model for the executive dashboard.
/// Stat tiles and sales charts come from the signed-in agency. The review grids load on their own.
/// </summary>
public sealed class DashboardViewModel
{
    #region Fields & Constants

    private static readonly CultureInfo IndianEnglish = CultureInfo.GetCultureInfo("en-IN");
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    private const string ExecutivePageTitle = "Executive Dashboard";
    private const string TotalClientsTitle = "Total Clients";
    private const string TotalPoliciesTitle = "Total Policies";
    private const string ExpiredPoliciesTitle = "Expired Policies";
    private const string DuePoliciesTitle = "Due Policies";
    private const string ExpiredPoliciesSubtext = "Past the due date";
    private const string DuePoliciesSubtext = "Due within 30 days";
    private const string InsuranceTypeElementId = "kt_dashboard_sales_by_insurance_type";
    private const string CompanyElementId = "kt_dashboard_sales_by_company";
    private const string InsuranceTypeTitle = "Sales by Insurance Type";
    private const string CompanyTitle = "Sales by Company";
    private const string PremiumAxisTitle = "Premium (₹)";

    #endregion

    #region Properties

    /// <summary>
    /// Heading shown in the page subheader.
    /// </summary>
    public string PageTitle { get; init; } = ExecutivePageTitle;

    /// <summary>
    /// Top-row stat tiles.
    /// </summary>
    public IReadOnlyList<StatCardWidgetViewModel> Stats { get; init; } = [];

    /// <summary>
    /// Second-row sales column charts.
    /// </summary>
    public IReadOnlyList<SalesColumnChartViewModel> SalesCharts { get; init; } = [];

    /// <summary>
    /// Period dropdown options. Codes and labels come from <see cref="DashboardChartPeriod"/>.
    /// </summary>
    public IReadOnlyList<DashboardChartPeriodOption> ChartPeriodOptions { get; init; } = DashboardChartPeriod.Options;

    /// <summary>
    /// Period selected on first render. Always Last 6 months.
    /// </summary>
    public string SelectedChartPeriod { get; init; } = DashboardChartPeriod.Last6MonthsCode;

    #endregion

    #region Public Methods

    /// <summary>
    /// Builds the four tiles and both sales charts for one Kolkata window.
    /// A null overview is the view when no tenant is opened: zeros, the real subtext, and empty series.
    /// </summary>
    public static DashboardViewModel FromOverview(DashboardOverview? overview, DashboardOverviewWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var categories = window.SalesMonths.Select(MonthLabel).ToArray();
        var periodLabel = categories.Length == 0
            ? string.Empty
            : $"{categories[0]} \u2013 {categories[^1]}";

        return new DashboardViewModel
        {
            PageTitle = ExecutivePageTitle,
            Stats = BuildStats(overview),
            SalesCharts =
            [
                BuildChart(
                    InsuranceTypeElementId,
                    InsuranceTypeTitle,
                    periodLabel,
                    categories,
                    overview == null ? [] : Pivot(overview.InsuranceTypeSales, window.SalesMonths)),
                BuildChart(
                    CompanyElementId,
                    CompanyTitle,
                    periodLabel,
                    categories,
                    overview == null ? [] : Pivot(overview.CompanySales, window.SalesMonths))
            ],
            ChartPeriodOptions = DashboardChartPeriod.Options,
            SelectedChartPeriod = DashboardChartPeriod.Last6MonthsCode
        };
    }

    /// <summary>
    /// Builds both sales charts for one period.
    /// A null sales payload is the SuperAdmin view: the period buckets and empty series.
    /// </summary>
    public static IReadOnlyList<SalesColumnChartViewModel> FromSalesCharts(
        DashboardSalesCharts? sales,
        DashboardChartPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        return
        [
            BuildChart(
                InsuranceTypeElementId,
                InsuranceTypeTitle,
                period.PeriodLabel,
                period.Labels,
                sales == null ? [] : Pivot(sales.InsuranceTypeSales, period.BucketStarts)),
            BuildChart(
                CompanyElementId,
                CompanyTitle,
                period.PeriodLabel,
                period.Labels,
                sales == null ? [] : Pivot(sales.CompanySales, period.BucketStarts))
        ];
    }

    #endregion

    #region Private Helpers

    private static IReadOnlyList<StatCardWidgetViewModel> BuildStats(DashboardOverview? overview)
    {
        var clients = overview?.TotalClients ?? 0;
        var added = overview?.ClientsAddedThisMonth ?? 0;
        var policies = overview?.TotalPolicies ?? 0;
        var started = overview?.PoliciesStartedThisMonth ?? 0;
        var expired = overview?.ExpiredPolicies ?? 0;
        var due = overview?.DuePolicies ?? 0;

        return
        [
            Tile(TotalClientsTitle, clients, $"{FormatCount(added)} added this month", StatCardTheme.Primary, StatCardIcon.Clients),
            Tile(TotalPoliciesTitle, policies, $"{FormatCount(started)} started this month", StatCardTheme.Success, StatCardIcon.Policies),
            Tile(ExpiredPoliciesTitle, expired, ExpiredPoliciesSubtext, StatCardTheme.Danger, StatCardIcon.ExpiredPolicies),
            Tile(DuePoliciesTitle, due, DuePoliciesSubtext, StatCardTheme.Warning, StatCardIcon.DuePolicies)
        ];
    }

    private static StatCardWidgetViewModel Tile(
        string title,
        int value,
        string subtext,
        StatCardTheme theme,
        StatCardIcon icon)
        => new()
        {
            Title = title,
            Value = FormatCount(value),
            Subtext = subtext,
            Theme = theme,
            Icon = icon
        };

    private static SalesColumnChartViewModel BuildChart(
        string elementId,
        string title,
        string periodLabel,
        IReadOnlyList<string> categories,
        IReadOnlyList<SalesChartSeriesViewModel> series)
        => new()
        {
            ElementId = elementId,
            Title = title,
            PeriodLabel = periodLabel,
            ValueAxisTitle = PremiumAxisTitle,
            Categories = categories,
            Series = series
        };

    private static IReadOnlyList<SalesChartSeriesViewModel> Pivot(
        IReadOnlyList<DashboardSalesPoint> points,
        IReadOnlyList<DateOnly> buckets)
    {
        var indexByBucket = new Dictionary<DateOnly, int>(buckets.Count);
        for (var index = 0; index < buckets.Count; index++)
            indexByBucket[buckets[index]] = index;

        var totals = new Dictionary<string, decimal[]>(StringComparer.Ordinal);
        foreach (var point in points)
        {
            if (string.IsNullOrWhiteSpace(point.Name) || !indexByBucket.TryGetValue(point.BucketStart, out var bucketIndex))
                continue;

            if (!totals.TryGetValue(point.Name, out var values))
            {
                values = new decimal[buckets.Count];
                totals[point.Name] = values;
            }

            values[bucketIndex] += point.Premium;
        }

        return totals
            .Where(pair => HasNonZeroMonth(pair.Value))
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new SalesChartSeriesViewModel
            {
                Name = pair.Key,
                Values = pair.Value
            })
            .ToArray();
    }

    private static bool HasNonZeroMonth(decimal[] values)
    {
        foreach (var value in values)
        {
            if (value != 0m)
                return true;
        }

        return false;
    }

    private static string FormatCount(int value)
        => value.ToString("N0", IndianEnglish);

    private static string MonthLabel(DateOnly month)
        => month.ToString("MMM yy", English);

    #endregion
}
