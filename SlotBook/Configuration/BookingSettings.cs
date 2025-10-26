namespace SlotBook.Configuration;

public class BookingSettings
{
    public int SlotLengthMinutes { get; set; }
    public WorkingHoursSettings WorkingHours { get; set; } = null!;
    public List<string> WorkingDays { get; set; } = new();
    public string TimeDisplayFormat { get; set; } = "24-hour";
    public int MaxWeeksInFuture { get; set; }
}

public class WorkingHoursSettings
{
    public string StartTime { get; set; } = null!;
    public string EndTime { get; set; } = null!;
}
