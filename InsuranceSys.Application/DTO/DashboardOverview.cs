namespace InsuranceSys.Application.DTO;

/// <summary>
/// Tile counts and raw sales rows returned by Dashboard_Overview_Get.
/// </summary>
public sealed class DashboardOverview
{
    /// <summary>Active customers in the tenant.</summary>
    public int TotalClients { get; init; }

    /// <summary>Active customers whose CreatedOn falls in the Kolkata month of the as-of date.</summary>
    public int ClientsAddedThisMonth { get; init; }

    /// <summary>Active policies joined to an active customer.</summary>
    public int TotalPolicies { get; init; }

    /// <summary>Active policies whose start date falls in the Kolkata month of the as-of date.</summary>
    public int PoliciesStartedThisMonth { get; init; }

    /// <summary>Active policies whose due date is before the as-of date.</summary>
    public int ExpiredPolicies { get; init; }

    /// <summary>Active policies due from the as-of date through the due window.</summary>
    public int DuePolicies { get; init; }

    /// <summary>Gross premium by insurance type. Months with no premium are absent.</summary>
    public IReadOnlyList<DashboardSalesPoint> InsuranceTypeSales { get; init; } = [];

    /// <summary>Gross premium by company. Months with no premium are absent.</summary>
    public IReadOnlyList<DashboardSalesPoint> CompanySales { get; init; } = [];
}

/// <summary>
/// One bucket of gross premium for a named insurance type or company.
/// </summary>
public sealed class DashboardSalesPoint
{
    /// <summary>
    /// Bucket start this premium belongs to.
    /// Month buckets use the first day of the month. Day buckets use the policy start date.
    /// Dashboard_Overview_Get still returns this date in the MonthStart column.
    /// </summary>
    public DateOnly BucketStart { get; init; }

    /// <summary>Insurance type name or company name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Sum of gross premium for that name in that bucket.</summary>
    public decimal Premium { get; init; }
}
