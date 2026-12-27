namespace InsuranceSys.Application;

/// <summary>
/// Kolkata calendar rules for the dashboard review list and the reminder log date.
/// </summary>
public static class KolkataReminderCalendar
{
    /// <summary>Policies due today or within this many days are listed.</summary>
    public const int DueWindowDays = 30;

    /// <summary>Birthdays and anniversaries today or within this many days are listed.</summary>
    public const int OccasionWindowDays = 7;

    private static readonly TimeZoneInfo Kolkata = ResolveKolkata();

    /// <summary>Today's calendar date in Asia/Kolkata.</summary>
    public static DateOnly Today(DateTime utcNow)
        => DateOnly.FromDateTime(ToLocal(utcNow));

    /// <summary>The Kolkata local clock time for a UTC instant.</summary>
    public static DateTime ToLocal(DateTime utcNow)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), Kolkata);

    /// <summary>Converts a Kolkata local clock time to UTC.</summary>
    public static DateTime ToUtc(DateTime kolkataLocal)
        => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(kolkataLocal, DateTimeKind.Unspecified), Kolkata);

    /// <summary>True when <paramref name="date"/> is today or no later than <paramref name="windowDays"/> after today.</summary>
    public static bool IsOnOrWithin(DateOnly date, DateOnly today, int windowDays)
        => date >= today && date <= today.AddDays(windowDays);

    /// <summary>
    /// Projects a month and day onto the upcoming occurrence inside the window.
    /// A 29 February date is observed on 28 February when that year is not a leap year.
    /// A window that crosses 1 January uses the next year's occurrence.
    /// </summary>
    public static bool TryGetUpcomingOccurrence(DateOnly monthAndDay, DateOnly today, int windowDays, out DateOnly occurrence)
    {
        var thisYear = Project(monthAndDay, today.Year);
        if (IsOnOrWithin(thisYear, today, windowDays))
        {
            occurrence = thisYear;
            return true;
        }

        var nextYear = Project(monthAndDay, today.Year + 1);
        if (IsOnOrWithin(nextYear, today, windowDays))
        {
            occurrence = nextYear;
            return true;
        }

        occurrence = default;
        return false;
    }

    /// <summary>Date-only value of a stored date picker value. The time component is ignored.</summary>
    public static DateOnly? ToDateOnly(DateTime? value)
        => value.HasValue ? DateOnly.FromDateTime(value.Value) : null;

    private static DateOnly Project(DateOnly source, int year)
    {
        if (source.Month == 2 && source.Day == 29 && !DateTime.IsLeapYear(year))
            return new DateOnly(year, 2, 28);

        return new DateOnly(year, source.Month, source.Day);
    }

    private static TimeZoneInfo ResolveKolkata()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Kolkata", out var kolkata))
            return kolkata;

        return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
    }
}
