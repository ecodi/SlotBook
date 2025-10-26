namespace SlotBook.Models.ViewModels;

public class CalendarViewModel
{
    public DateTime WeekStartDate { get; set; }          // Monday of displayed week
    public DateTime WeekEndDate { get; set; }            // Sunday of displayed week
    public List<DayViewModel> Days { get; set; } = new();
    public int CurrentWeekOffset { get; set; }           // For navigation
    public bool CanNavigatePrevious { get; set; }        // False if showing past beyond limit
    public bool CanNavigateNext { get; set; }            // False if showing week 12
    public string TimeDisplayFormat { get; set; } = "24-hour";
}

public class DayViewModel
{
    public DateTime Date { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsToday { get; set; }
    public bool IsPast { get; set; }
    public bool IsWorkingDay { get; set; }               // Based on configuration
    public List<SlotViewModel> Slots { get; set; } = new();
}

public class SlotViewModel
{
    public DateTime SlotDateTime { get; set; }
    public string DisplayTime { get; set; } = string.Empty;
    public SlotStatus Status { get; set; }               // Available, MyBooking, Taken
    public int? BookingId { get; set; }                  // Null if not booked
    public bool IsClickable { get; set; }                // False for past/current day slots
}
