using System.Collections.Immutable;
using System.Data;
using System.Globalization;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Reads dashboard tile counts and six-month sales through the current request's tenant connection.
/// </summary>
public sealed class DashboardOverviewRepository : IDashboardOverviewService
{
    #region Fields & Constants

    private const string ProcedureName = "Dashboard_Overview_Get";
    private const string SalesChartProcedureName = "Dashboard_SalesChart_Get";

    private readonly IAdoNetDBContext _dbcontext;

    #endregion

    #region Constructor

    /// <summary>Creates the overview repository for the current request's tenant connection.</summary>
    public DashboardOverviewRepository(IAdoNetDBContext dbcontext)
    {
        _dbcontext = dbcontext;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Loads tile counts and raw sales rows from Dashboard_Overview_Get.
    /// </summary>
    public async Task<DashboardOverview> GetOverviewAsync(DashboardOverviewWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var parameters = new Dictionary<string, object>
        {
            ["@AsOfDate"] = ToSqlDate(window.AsOfDate),
            ["@MonthStart"] = ToSqlDate(window.MonthStart),
            ["@NextMonthStart"] = ToSqlDate(window.NextMonthStart),
            ["@RangeStart"] = ToSqlDate(window.RangeStart),
            ["@RangeEnd"] = ToSqlDate(window.RangeEnd),
            ["@DueWindowDays"] = window.DueWindowDays
        }.ToImmutableDictionary();

        var data = await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, ProcedureName)
            .ConfigureAwait(false);

        if (data.Tables.Count < 3 || data.Tables[0].Rows.Count == 0)
            throw new InvalidOperationException("Dashboard_Overview_Get did not return the tile and sales results.");

        var counts = data.Tables[0].Rows[0];
        return new DashboardOverview
        {
            TotalClients = ReadInt(counts, "TotalClients"),
            ClientsAddedThisMonth = ReadInt(counts, "ClientsAddedThisMonth"),
            TotalPolicies = ReadInt(counts, "TotalPolicies"),
            PoliciesStartedThisMonth = ReadInt(counts, "PoliciesStartedThisMonth"),
            ExpiredPolicies = ReadInt(counts, "ExpiredPolicies"),
            DuePolicies = ReadInt(counts, "DuePolicies"),
            InsuranceTypeSales = ReadPoints(data.Tables[1]),
            CompanySales = ReadPoints(data.Tables[2])
        };
    }

    /// <summary>
    /// Loads raw sales rows from Dashboard_SalesChart_Get for one chart period.
    /// </summary>
    public async Task<DashboardSalesCharts> GetSalesChartsAsync(DashboardChartPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);

        var parameters = new Dictionary<string, object>
        {
            ["@RangeStart"] = ToSqlDate(period.RangeStart),
            ["@RangeEnd"] = ToSqlDate(period.RangeEnd),
            ["@Granularity"] = period.Granularity
        }.ToImmutableDictionary();

        var data = await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, SalesChartProcedureName)
            .ConfigureAwait(false);

        if (data.Tables.Count < 2)
            throw new InvalidOperationException("Dashboard_SalesChart_Get did not return both sales results.");

        return new DashboardSalesCharts
        {
            InsuranceTypeSales = ReadPoints(data.Tables[0]),
            CompanySales = ReadPoints(data.Tables[1])
        };
    }

    #endregion

    #region Private Helpers

    private static DateTime ToSqlDate(DateOnly date)
        => date.ToDateTime(TimeOnly.MinValue);

    private static int ReadInt(DataRow row, string column)
    {
        var value = row[column];
        return value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static IReadOnlyList<DashboardSalesPoint> ReadPoints(DataTable table)
    {
        var points = new List<DashboardSalesPoint>(table.Rows.Count);
        foreach (DataRow row in table.Rows)
        {
            var name = row["SeriesName"] == DBNull.Value
                ? string.Empty
                : Convert.ToString(row["SeriesName"], CultureInfo.InvariantCulture)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
                continue;

            points.Add(new DashboardSalesPoint
            {
                BucketStart = ReadMonth(ReadBucketValue(row)),
                Name = name,
                Premium = row["Premium"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(row["Premium"], CultureInfo.InvariantCulture)
            });
        }

        return points;
    }

    private static object ReadBucketValue(DataRow row)
    {
        if (row.Table.Columns.Contains("BucketStart"))
            return row["BucketStart"];

        return row["MonthStart"];
    }

    private static DateOnly ReadMonth(object value)
        => value switch
        {
            DateOnly date => date,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _ => DateOnly.FromDateTime(Convert.ToDateTime(value, CultureInfo.InvariantCulture))
        };

    #endregion
}
