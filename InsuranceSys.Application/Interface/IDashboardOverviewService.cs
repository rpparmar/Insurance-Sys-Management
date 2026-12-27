using InsuranceSys.Application;
using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Reads executive-dashboard tile counts and sales charts from the signed-in agency's tenant database.
/// </summary>
public interface IDashboardOverviewService
{
    /// <summary>
    /// Loads Dashboard_Overview_Get for the current tenant.
    /// Dates come from <paramref name="window"/> and are not taken from the request.
    /// </summary>
    Task<DashboardOverview> GetOverviewAsync(DashboardOverviewWindow window);

    /// <summary>
    /// Loads Dashboard_SalesChart_Get for one chart period.
    /// Dates come from <paramref name="period"/> and are not taken from the request.
    /// </summary>
    Task<DashboardSalesCharts> GetSalesChartsAsync(DashboardChartPeriod period);
}
