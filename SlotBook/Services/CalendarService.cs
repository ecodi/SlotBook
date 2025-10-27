using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Models.ViewModels;

namespace SlotBook.Services;

public class CalendarService : ICalendarService
{
    private readonly ApplicationDbContext _context;
    private readonly BookingSettings _settings;
    private readonly ITimeFormatter _timeFormatter;

    public CalendarService(
        ApplicationDbContext context,
        IOptions<BookingSettings> settings,
        ITimeFormatter timeFormatter)
    {
        _context = context;
        _settings = settings.Value;
        _timeFormatter = timeFormatter;
    }

    public async Task<CalendarViewModel> BuildWeeklyCalendarAsync(int userId, int weekOffset)
    {
        // Constrain future navigation to MaxWeeksInFuture
        if (weekOffset > _settings.MaxWeeksInFuture)
        {
            weekOffset = _settings.MaxWeeksInFuture;
        }

        // Calculate week boundaries
        var today = DateTime.UtcNow.Date;
        var weekStartDate = GetStartOfWeek(today).AddDays(7 * weekOffset);
        var weekEndDate = weekStartDate.AddDays(7);

        // Fetch all bookings for the week
        var allBookings = await _context.Bookings
            .Include(b => b.User)
            .Where(b => b.SlotDateTime >= weekStartDate && b.SlotDateTime < weekEndDate)
            .AsNoTracking()
            .ToListAsync();

        // Parse working hours
        var startTime = TimeSpan.Parse(_settings.WorkingHours.StartTime);
        var endTime = TimeSpan.Parse(_settings.WorkingHours.EndTime);

        // Build days
        var days = new List<DayViewModel>();
        for (int i = 0; i < 7; i++)
        {
            var date = weekStartDate.AddDays(i);
            var dayName = date.DayOfWeek.ToString();
            var isWorkingDay = _settings.WorkingDays.Contains(dayName, StringComparer.OrdinalIgnoreCase);

            var slots = new List<SlotViewModel>();

            // Generate time slots for working days
            if (isWorkingDay)
            {
                slots = GenerateSlots(date, startTime, endTime, allBookings, userId, DateTime.UtcNow);
            }

            days.Add(new DayViewModel
            {
                Date = date,
                DayName = dayName,
                IsToday = date == today,
                IsPast = date < today,
                IsWorkingDay = isWorkingDay,
                Slots = slots
            });
        }

        return new CalendarViewModel
        {
            WeekStartDate = weekStartDate,
            WeekEndDate = weekEndDate,
            Days = days,
            CurrentWeekOffset = weekOffset,
            CanNavigatePrevious = true, // Always allow previous navigation per PRD US-006
            CanNavigateNext = weekOffset < _settings.MaxWeeksInFuture,
            TimeDisplayFormat = _settings.TimeDisplayFormat
        };
    }

    private List<SlotViewModel> GenerateSlots(
        DateTime date, 
        TimeSpan startTime, 
        TimeSpan endTime, 
        List<Booking> allBookings, 
        int userId,
        DateTime currentTime)
    {
        var slots = new List<SlotViewModel>();
        var currentSlotTime = startTime;

        while (currentSlotTime < endTime)
        {
            var slotDateTime = date.Add(currentSlotTime);
            var booking = allBookings.FirstOrDefault(b => b.SlotDateTime == slotDateTime);

            SlotStatus status;
            int? bookingId = null;
            bool isClickable;

            if (slotDateTime <= currentTime)
            {
                status = SlotStatus.Disabled;
                isClickable = false;
            }
            else if (booking != null && booking.UserId == userId)
            {
                status = SlotStatus.MyBooking;
                bookingId = booking.Id;
                isClickable = true;
            }
            else if (booking != null)
            {
                status = SlotStatus.Taken;
                isClickable = false;
            }
            else
            {
                status = SlotStatus.Available;
                isClickable = true;
            }

            slots.Add(new SlotViewModel
            {
                SlotDateTime = slotDateTime,
                DisplayTime = _timeFormatter.Format(currentSlotTime),
                Status = status,
                BookingId = bookingId,
                IsClickable = isClickable
            });

            currentSlotTime = currentSlotTime.Add(TimeSpan.FromMinutes(_settings.SlotLengthMinutes));
        }

        return slots;
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }
}
