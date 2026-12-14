namespace InsuranceSys.Application;

/// <summary>
/// Kolkata dates supplied to Dashboard_Overview_Get. The request does not choose them.
/// </summary>
public sealed class DashboardOverviewWindow
{
    #region Fields & Constants

    /// <summary>Sales charts cover this many calendar months, ending with the month of the as-of date.</summary>
    public const int SalesMonthCount = 6;

    #endregion

    #region Constructor

    private DashboardOverviewWindow(
        DateOnly asOfDate,
        DateOnly monthStart,
        DateOnly nextMonthStart,
        DateOnly rangeStart,
        DateOnly rangeEnd,
        int dueWindowDays,
        IReadOnlyList<DateOnly> salesMonths)
    {
        AsOfDate = asOfDate;
        MonthStart = monthStart;
        NextMonthStart = nextMonthStart;
        RangeStart = rangeStart;
        RangeEnd = rangeEnd;
        DueWindowDays = dueWindowDays;
        SalesMonths = salesMonths;
    }

    #endregion

    #region Properties

    /// <summary>Today in Asia/Kolkata. Passed to the procedure as @AsOfDate.</summary>
    public DateOnly AsOfDate { get; }

    /// <summary>First day of the Kolkata month that contains <see cref="AsOfDate"/>. Passed as @MonthStart.</summary>
    public DateOnly MonthStart { get; }

    /// <summary>First day of the following Kolkata month. Passed as @NextMonthStart.</summary>
    public DateOnly NextMonthStart { get; }

    /// <summary>First day of the oldest of the six sales months. Passed as @RangeStart.</summary>
    public DateOnly RangeStart { get; }

    /// <summary>Same date as <see cref="NextMonthStart"/>. Passed as @RangeEnd.</summary>
    public DateOnly RangeEnd { get; }

    /// <summary>Length of the due-policy window. Passed as @DueWindowDays.</summary>
    public int DueWindowDays { get; }

    /// <summary>The six sales months, oldest first.</summary>
    public IReadOnlyList<DateOnly> SalesMonths { get; }

    #endregion

    #region Public Methods

    /// <summary>
    /// Builds the window from the Kolkata calendar date of <paramref name="utcNow"/>.
    /// </summary>
    public static DashboardOverviewWindow ForUtcNow(DateTime utcNow)
    {
        var asOfDate = KolkataReminderCalendar.Today(utcNow);
        var monthStart = new DateOnly(asOfDate.Year, asOfDate.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);
        var rangeStart = monthStart.AddMonths(1 - SalesMonthCount);
        var salesMonths = new DateOnly[SalesMonthCount];
        for (var index = 0; index < SalesMonthCount; index++)
            salesMonths[index] = rangeStart.AddMonths(index);

        return new DashboardOverviewWindow(
            asOfDate,
            monthStart,
            nextMonthStart,
            rangeStart,
            nextMonthStart,
            KolkataReminderCalendar.DueWindowDays,
            salesMonths);
    }

    #endregion
}
