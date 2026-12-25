using System.Globalization;

namespace InsuranceSys.Application;

/// <summary>
/// One sales-chart period for the executive dashboard.
/// Dates come from the Kolkata calendar and the server clock. The request carries only the period code.
/// </summary>
public sealed class DashboardChartPeriod
{
    #region Fields & Constants

    /// <summary>Stable code for the last 15 Kolkata days, including today.</summary>
    public const string Last15DaysCode = "Last15Days";

    /// <summary>Stable code for the whole Kolkata calendar month of today.</summary>
    public const string CurrentMonthCode = "CurrentMonth";

    /// <summary>Stable code for the whole previous Kolkata calendar month.</summary>
    public const string LastMonthCode = "LastMonth";

    /// <summary>Stable code for the existing six-month sales window. This is the default.</summary>
    public const string Last6MonthsCode = "Last6Months";

    /// <summary>Dropdown label for <see cref="Last15DaysCode"/>.</summary>
    public const string Last15DaysLabel = "Last 15 days";

    /// <summary>Dropdown label for <see cref="CurrentMonthCode"/>.</summary>
    public const string CurrentMonthLabel = "Current month";

    /// <summary>Dropdown label for <see cref="LastMonthCode"/>.</summary>
    public const string LastMonthLabel = "Last month";

    /// <summary>Dropdown label for <see cref="Last6MonthsCode"/>.</summary>
    public const string Last6MonthsLabel = "Last 6 months";

    /// <summary>Procedure granularity that buckets premium by policy start date.</summary>
    public const string DayGranularity = "Day";

    /// <summary>Procedure granularity that buckets premium by calendar month.</summary>
    public const string MonthGranularity = "Month";

    private const int Last15DayCount = 15;

    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    #endregion

    #region Constructor

    private DashboardChartPeriod(
        string code,
        string label,
        DateOnly rangeStart,
        DateOnly rangeEnd,
        string granularity,
        IReadOnlyList<DateOnly> bucketStarts,
        IReadOnlyList<string> labels,
        string periodLabel)
    {
        Code = code;
        Label = label;
        RangeStart = rangeStart;
        RangeEnd = rangeEnd;
        Granularity = granularity;
        BucketStarts = bucketStarts;
        Labels = labels;
        PeriodLabel = periodLabel;
    }

    #endregion

    #region Properties

    /// <summary>Stable period code posted by the dropdown.</summary>
    public string Code { get; }

    /// <summary>Dropdown label for this period.</summary>
    public string Label { get; }

    /// <summary>Inclusive first date of the sales window.</summary>
    public DateOnly RangeStart { get; }

    /// <summary>Exclusive end date of the sales window.</summary>
    public DateOnly RangeEnd { get; }

    /// <summary><see cref="DayGranularity"/> or <see cref="MonthGranularity"/>.</summary>
    public string Granularity { get; }

    /// <summary>Ordered bucket start dates that the charts plot.</summary>
    public IReadOnlyList<DateOnly> BucketStarts { get; }

    /// <summary>Axis labels aligned with <see cref="BucketStarts"/>.</summary>
    public IReadOnlyList<string> Labels { get; }

    /// <summary>Card sub-heading for this period.</summary>
    public string PeriodLabel { get; }

    /// <summary>True when this period buckets premium by day.</summary>
    public bool IsDayGranularity => Granularity == DayGranularity;

    #endregion

    #region Public Methods

    /// <summary>
    /// Dropdown options in display order. Codes and labels come from this one definition.
    /// </summary>
    public static IReadOnlyList<DashboardChartPeriodOption> Options { get; } =
    [
        new(Last15DaysCode, Last15DaysLabel),
        new(CurrentMonthCode, CurrentMonthLabel),
        new(LastMonthCode, LastMonthLabel),
        new(Last6MonthsCode, Last6MonthsLabel)
    ];

    /// <summary>
    /// Builds the period for <paramref name="utcNow"/>.
    /// An unknown or empty <paramref name="code"/> falls back to Last 6 months and never reads a date from the request.
    /// </summary>
    public static DashboardChartPeriod ForUtcNow(DateTime utcNow, string? code)
    {
        var today = KolkataReminderCalendar.Today(utcNow);
        var resolved = ResolveCode(code);

        return resolved switch
        {
            Last15DaysCode => BuildDayPeriod(
                Last15DaysCode,
                Last15DaysLabel,
                today.AddDays(1 - Last15DayCount),
                today.AddDays(1)),
            CurrentMonthCode => BuildCurrentMonth(today),
            LastMonthCode => BuildLastMonth(today),
            _ => BuildLast6Months(today)
        };
    }

    #endregion

    #region Private Helpers

    private static string ResolveCode(string? code)
    {
        if (string.Equals(code, Last15DaysCode, StringComparison.Ordinal)
            || string.Equals(code, CurrentMonthCode, StringComparison.Ordinal)
            || string.Equals(code, LastMonthCode, StringComparison.Ordinal)
            || string.Equals(code, Last6MonthsCode, StringComparison.Ordinal))
        {
            return code!;
        }

        return Last6MonthsCode;
    }

    private static DashboardChartPeriod BuildCurrentMonth(DateOnly today)
    {
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        return BuildDayPeriod(CurrentMonthCode, CurrentMonthLabel, monthStart, monthStart.AddMonths(1));
    }

    private static DashboardChartPeriod BuildLastMonth(DateOnly today)
    {
        var thisMonthStart = new DateOnly(today.Year, today.Month, 1);
        var lastMonthStart = thisMonthStart.AddMonths(-1);
        return BuildDayPeriod(LastMonthCode, LastMonthLabel, lastMonthStart, thisMonthStart);
    }

    private static DashboardChartPeriod BuildLast6Months(DateOnly today)
    {
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var rangeStart = monthStart.AddMonths(1 - DashboardOverviewWindow.SalesMonthCount);
        var rangeEnd = monthStart.AddMonths(1);
        var buckets = new DateOnly[DashboardOverviewWindow.SalesMonthCount];
        var labels = new string[DashboardOverviewWindow.SalesMonthCount];
        for (var index = 0; index < DashboardOverviewWindow.SalesMonthCount; index++)
        {
            buckets[index] = rangeStart.AddMonths(index);
            labels[index] = buckets[index].ToString("MMM yy", English);
        }

        var periodLabel = labels.Length == 0
            ? string.Empty
            : $"{labels[0]} \u2013 {labels[^1]}";

        return new DashboardChartPeriod(
            Last6MonthsCode,
            Last6MonthsLabel,
            rangeStart,
            rangeEnd,
            MonthGranularity,
            buckets,
            labels,
            periodLabel);
    }

    private static DashboardChartPeriod BuildDayPeriod(
        string code,
        string label,
        DateOnly rangeStart,
        DateOnly rangeEnd)
    {
        var dayCount = rangeEnd.DayNumber - rangeStart.DayNumber;
        var buckets = new DateOnly[dayCount];
        var labels = new string[dayCount];
        for (var index = 0; index < dayCount; index++)
        {
            buckets[index] = rangeStart.AddDays(index);
            labels[index] = buckets[index].ToString("dd MMM", English);
        }

        var lastInclusive = rangeEnd.AddDays(-1);
        var periodLabel = dayCount <= 0
            ? string.Empty
            : $"{rangeStart.ToString("dd MMM", English)} \u2013 {lastInclusive.ToString("dd MMM yyyy", English)}";

        return new DashboardChartPeriod(
            code,
            label,
            rangeStart,
            rangeEnd,
            DayGranularity,
            buckets,
            labels,
            periodLabel);
    }

    #endregion
}

/// <summary>
/// One dropdown option for the dashboard sales-chart period.
/// </summary>
public sealed record DashboardChartPeriodOption(string Code, string Label);
