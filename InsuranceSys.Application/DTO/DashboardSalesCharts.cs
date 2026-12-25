namespace InsuranceSys.Application.DTO;

/// <summary>
/// Raw sales rows for one dashboard chart period.
/// </summary>
public sealed class DashboardSalesCharts
{
    /// <summary>Gross premium by insurance type. Buckets with no premium are absent.</summary>
    public IReadOnlyList<DashboardSalesPoint> InsuranceTypeSales { get; init; } = [];

    /// <summary>Gross premium by company. Buckets with no premium are absent.</summary>
    public IReadOnlyList<DashboardSalesPoint> CompanySales { get; init; } = [];
}
