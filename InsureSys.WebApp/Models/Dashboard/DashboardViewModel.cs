namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Page model for the executive dashboard.
/// Stat tiles and sales charts stay on the static sample. The review list is loaded for the signed-in agency.
/// </summary>
public sealed class DashboardViewModel
{
    private const string UpcomingRenewalsElementId = "kt_dashboard_upcoming_renewals";
    private const string UpcomingRenewalsTitle = "Upcoming Renewals & Due Premium";
    private const string UpcomingRenewalsSubtitle = "Policies due in 30 days, and birthdays or anniversaries in the next 7 days";

    private static readonly string[] SampleSalesMonths = ["May", "Jun", "Jul", "Aug", "Sep", "Oct"];

    /// <summary>
    /// Heading shown in the page subheader.
    /// </summary>
    public string PageTitle { get; init; } = "Executive Dashboard";

    /// <summary>
    /// Top-row stat tiles. Empty when no metrics are available.
    /// </summary>
    public IReadOnlyList<StatCardWidgetViewModel> Stats { get; init; } = [];

    /// <summary>
    /// Second-row sales column charts. Empty when no chart samples are available.
    /// </summary>
    public IReadOnlyList<SalesColumnChartViewModel> SalesCharts { get; init; } = [];

    /// <summary>
    /// Full-width renewals card under the charts. Items are empty when nothing is due.
    /// </summary>
    public UpcomingRenewalsWidgetViewModel UpcomingRenewals { get; init; } = new()
    {
        ElementId = UpcomingRenewalsElementId,
        Title = UpcomingRenewalsTitle,
        Subtitle = UpcomingRenewalsSubtitle
    };

    /// <summary>
    /// Builds the stat tiles and sales charts from static sample metrics.
    /// The review list shell is empty here; the dashboard fills it from the signed-in agency.
    /// </summary>
    public static DashboardViewModel CreatePhaseOneSample()
    {
        return new DashboardViewModel
        {
            PageTitle = "Executive Dashboard",
            SalesCharts =
            [
                CreateInsuranceTypeSalesChart(),
                CreateCompanySalesChart()
            ],
            Stats =
            [
                new StatCardWidgetViewModel
                {
                    Title = "Total Clients",
                    Value = "1,248",
                    Subtext = "+4.2% this month",
                    Theme = StatCardTheme.Primary,
                    Icon = StatCardIcon.Clients
                },
                new StatCardWidgetViewModel
                {
                    Title = "Total Policies",
                    Value = "3,860",
                    Subtext = "+1.8% this month",
                    Theme = StatCardTheme.Success,
                    Icon = StatCardIcon.Policies
                },
                new StatCardWidgetViewModel
                {
                    Title = "Expired Policies",
                    Value = "126",
                    Subtext = "12 due for renewal follow-up",
                    Theme = StatCardTheme.Danger,
                    Icon = StatCardIcon.ExpiredPolicies
                },
                new StatCardWidgetViewModel
                {
                    Title = "Due Policies",
                    Value = "84",
                    Subtext = "Due within 30 days",
                    Theme = StatCardTheme.Warning,
                    Icon = StatCardIcon.DuePolicies
                }
            ],
            UpcomingRenewals = CreateUpcomingRenewals()
        };
    }

    /// <summary>
    /// Sample grouped columns for premium by insurance type across May–Oct 2026.
    /// </summary>
    private static SalesColumnChartViewModel CreateInsuranceTypeSalesChart()
    {
        return new SalesColumnChartViewModel
        {
            ElementId = "kt_dashboard_sales_by_insurance_type",
            Title = "Sales by Insurance Type",
            PeriodLabel = "May 2026 – Oct 2026",
            ValueAxisTitle = "Premium (₹)",
            Categories = SampleSalesMonths,
            Series =
            [
                new SalesChartSeriesViewModel
                {
                    Name = "Motor",
                    Values = [420000m, 455000m, 438000m, 492000m, 510000m, 548000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "Health",
                    Values = [310000m, 298000m, 342000m, 365000m, 351000m, 390000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "Life",
                    Values = [275000m, 289000m, 301000m, 294000m, 328000m, 346000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "Personal Accident",
                    Values = [86000m, 92000m, 88000m, 97000m, 104000m, 111000m]
                }
            ]
        };
    }

    /// <summary>
    /// Sample grouped columns for premium by insurer across the same May–Oct 2026 window.
    /// </summary>
    private static SalesColumnChartViewModel CreateCompanySalesChart()
    {
        return new SalesColumnChartViewModel
        {
            ElementId = "kt_dashboard_sales_by_company",
            Title = "Sales by Company",
            PeriodLabel = "May 2026 – Oct 2026",
            ValueAxisTitle = "Premium (₹)",
            Categories = SampleSalesMonths,
            Series =
            [
                new SalesChartSeriesViewModel
                {
                    Name = "HDFC ERGO",
                    Values = [265000m, 278000m, 291000m, 304000m, 318000m, 336000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "ICICI Lombard",
                    Values = [242000m, 236000m, 258000m, 271000m, 264000m, 289000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "Bajaj Allianz",
                    Values = [198000m, 214000m, 207000m, 226000m, 239000m, 251000m]
                },
                new SalesChartSeriesViewModel
                {
                    Name = "New India",
                    Values = [176000m, 168000m, 183000m, 191000m, 188000m, 204000m]
                }
            ]
        };
    }

    /// <summary>
    /// Empty review-list shell. Live rows are assigned by the dashboard for the signed-in agency.
    /// </summary>
    private static UpcomingRenewalsWidgetViewModel CreateUpcomingRenewals()
    {
        return new UpcomingRenewalsWidgetViewModel
        {
            ElementId = UpcomingRenewalsElementId,
            Title = UpcomingRenewalsTitle,
            Subtitle = UpcomingRenewalsSubtitle
        };
    }
}
