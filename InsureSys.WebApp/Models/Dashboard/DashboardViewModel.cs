namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Page model for the executive dashboard.
/// Phase 1 exposes the stats row. Later phases add sibling collections for charts, tables, and timeline feeds.
/// </summary>
public sealed class DashboardViewModel
{
    /// <summary>
    /// Heading shown in the page subheader.
    /// </summary>
    public string PageTitle { get; init; } = "Executive Dashboard";

    /// <summary>
    /// Top-row stat tiles. Empty when no metrics are available.
    /// </summary>
    public IReadOnlyList<StatCardWidgetViewModel> Stats { get; init; } = [];

    /// <summary>
    /// Builds the Phase 1 dashboard from static sample metrics.
    /// Replace this factory with an application service when live counts are available.
    /// </summary>
    public static DashboardViewModel CreatePhaseOneSample()
    {
        return new DashboardViewModel
        {
            PageTitle = "Executive Dashboard",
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
            ]
        };
    }
}
