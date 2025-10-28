namespace SlotBook.E2ETests.Helpers;

/// <summary>
/// Helper methods for generating test dates and times.
/// </summary>
public static class DateTimeHelpers
{
    /// <summary>
    /// Get next occurrence of specified day of week, starting from tomorrow.
    /// Ensures the date is at least 2 days in the future to avoid past/today slots.
    /// </summary>
    public static DateTime GetNextWeekday(DayOfWeek dayOfWeek, TimeSpan? time = null)
    {
        var targetTime = time ?? new TimeSpan(9, 0, 0);  // Default to 9:00 AM
        var today = DateTime.UtcNow.Date;
        var startDate = today.AddDays(2); // Start from day after tomorrow to ensure future slot

        var daysUntilTarget = ((int)dayOfWeek - (int)startDate.DayOfWeek + 7) % 7;
        if (daysUntilTarget == 0)
        {
            daysUntilTarget = 7; // If it's the same day, go to next week
        }

        return startDate.AddDays(daysUntilTarget).Add(targetTime);
    }

    /// <summary>
    /// Get next Monday at specified time.
    /// </summary>
    public static DateTime GetNextMondayAt(int hour, int minute = 0)
    {
        return GetNextWeekday(DayOfWeek.Monday, new TimeSpan(hour, minute, 0));
    }

    /// <summary>
    /// Get next Tuesday at specified time.
    /// </summary>
    public static DateTime GetNextTuesdayAt(int hour, int minute = 0)
    {
        return GetNextWeekday(DayOfWeek.Tuesday, new TimeSpan(hour, minute, 0));
    }

    /// <summary>
    /// Get next Wednesday at specified time.
    /// </summary>
    public static DateTime GetNextWednesdayAt(int hour, int minute = 0)
    {
        return GetNextWeekday(DayOfWeek.Wednesday, new TimeSpan(hour, minute, 0));
    }

    /// <summary>
    /// Get date N weeks from now at specified time.
    /// </summary>
    public static DateTime GetDateWeeksFromNow(int weeks, DayOfWeek dayOfWeek, int hour = 9, int minute = 0)
    {
        var baseDate = GetNextWeekday(dayOfWeek, new TimeSpan(hour, minute, 0));
        return baseDate.AddDays(7 * weeks);
    }
}
