using SlotBook.Models.ViewModels;

namespace SlotBook.Services;

public interface ICalendarService
{
    Task<CalendarViewModel> BuildWeeklyCalendarAsync(int userId, int weekOffset);
}
