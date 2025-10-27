using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Models.ViewModels;
using System.Security.Claims;

namespace SlotBook.Controllers;

[Authorize]
public class CalendarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CalendarController> _logger;
    private readonly BookingSettings _settings;

    public CalendarController(
        ApplicationDbContext context,
        ILogger<CalendarController> logger,
        IOptions<BookingSettings> settings)
    {
        _context = context;
        _logger = logger;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int weekOffset = 0)
    {
        // Validate weekOffset - allow past weeks (negative values) per PRD US-006
        // Constrain future navigation to MaxWeeksInFuture
        if (weekOffset > _settings.MaxWeeksInFuture)
        {
            weekOffset = _settings.MaxWeeksInFuture;
        }

        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return RedirectToAction("Login", "Auth");
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        // Calculate week boundaries
        var today = DateTime.UtcNow.Date;
        var weekStartDate = GetStartOfWeek(today).AddDays(7 * weekOffset);
        var weekEndDate = weekStartDate.AddDays(7);

        // Fetch all bookings for the week
        var allBookings = await _context.Bookings
            .Include(b => b.User)
            .Where(b => b.SlotDateTime >= weekStartDate && b.SlotDateTime < weekEndDate)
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
                var currentTime = startTime;
                while (currentTime < endTime)
                {
                    var slotDateTime = date.Add(currentTime);
                    var booking = allBookings.FirstOrDefault(b => b.SlotDateTime == slotDateTime);

                    SlotStatus status;
                    int? bookingId = null;
                    bool isClickable;

                    if (slotDateTime <= DateTime.UtcNow)
                    {
                        status = SlotStatus.Disabled;
                        isClickable = false;
                    }
                    else if (booking != null && booking.UserId == user.Id)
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
                        DisplayTime = FormatTime(currentTime),
                        Status = status,
                        BookingId = bookingId,
                        IsClickable = isClickable
                    });

                    currentTime = currentTime.Add(TimeSpan.FromMinutes(_settings.SlotLengthMinutes));
                }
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

        var viewModel = new CalendarViewModel
        {
            WeekStartDate = weekStartDate,
            WeekEndDate = weekEndDate,
            Days = days,
            CurrentWeekOffset = weekOffset,
            // Always allow previous navigation to view past booking history per PRD US-006
            CanNavigatePrevious = true,
            // Next available when weekOffset < MaxWeeksInFuture
            CanNavigateNext = weekOffset < _settings.MaxWeeksInFuture,
            TimeDisplayFormat = _settings.TimeDisplayFormat
        };

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookingRequest request)
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return Unauthorized(new { success = false, message = "User not authenticated" });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            return Unauthorized(new { success = false, message = "User not found" });
        }

        // Idempotency check - return existing booking if found
        var existingBooking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.IdempotencyKey == request.IdempotencyKey);

        if (existingBooking != null)
        {
            _logger.LogInformation("Idempotent booking request for key {Key}", request.IdempotencyKey);
            return Ok(new { success = true, message = "Slot booked successfully", bookingId = existingBooking.Id });
        }

        // Validate: Future date
        if (request.SlotDateTime <= DateTime.UtcNow)
        {
            return BadRequest(new { success = false, message = "Cannot book slots in the past or current time" });
        }

        // Validate: Booking window (12 weeks)
        var maxFutureDate = DateTime.UtcNow.AddDays(7 * _settings.MaxWeeksInFuture);
        if (request.SlotDateTime > maxFutureDate)
        {
            return BadRequest(new { success = false, message = $"Cannot book slots beyond {_settings.MaxWeeksInFuture} weeks in the future" });
        }

        // Validate: Working hours
        var startTime = TimeSpan.Parse(_settings.WorkingHours.StartTime);
        var endTime = TimeSpan.Parse(_settings.WorkingHours.EndTime);
        var slotTime = request.SlotDateTime.TimeOfDay;

        if (slotTime < startTime || slotTime >= endTime)
        {
            return BadRequest(new { success = false, message = $"Slot is outside working hours ({_settings.WorkingHours.StartTime} - {_settings.WorkingHours.EndTime})" });
        }

        // Validate: Working days
        var dayName = request.SlotDateTime.DayOfWeek.ToString();
        if (!_settings.WorkingDays.Contains(dayName, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new { success = false, message = "Slot is on a non-working day" });
        }

        // Validate: Slot alignment
        if (request.SlotDateTime.Minute % _settings.SlotLengthMinutes != 0 || request.SlotDateTime.Second != 0)
        {
            return BadRequest(new { success = false, message = $"Invalid slot time (must align with {_settings.SlotLengthMinutes}-minute intervals)" });
        }

        // Validate: One booking per day
        var bookingDate = request.SlotDateTime.Date;
        var existingBookingForDay = await _context.Bookings
            .AnyAsync(b => b.UserId == user.Id && b.SlotDateTime.Date == bookingDate);

        if (existingBookingForDay)
        {
            return BadRequest(new { success = false, message = "You already have a booking on this day" });
        }

        var booking = new Booking
        {
            UserId = user.Id,
            SlotDateTime = request.SlotDateTime,
            IdempotencyKey = request.IdempotencyKey
        };

        try
        {
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            _logger.LogInformation("User {Email} booked slot at {DateTime}", user.Email, request.SlotDateTime);
            return Ok(new { success = true, message = "Slot booked successfully!", bookingId = booking.Id });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict when booking slot at {DateTime}", request.SlotDateTime);
            return Conflict(new { success = false, message = "This slot was just booked by another user" });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqliteEx)
        {
            _logger.LogWarning(ex, "Failed to book slot at {DateTime}", request.SlotDateTime);

            if (sqliteEx.SqliteErrorCode == 19) // CONSTRAINT violation
            {
                if (sqliteEx.Message.Contains("SlotDateTime"))
                {
                    return Conflict(new { success = false, message = "This slot was just booked by another user" });
                }
                if (sqliteEx.Message.Contains("IdempotencyKey"))
                {
                    return Conflict(new { success = false, message = "Duplicate booking request detected" });
                }
            }

            return StatusCode(500, new { success = false, message = "An error occurred while booking the slot" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error booking slot at {DateTime}", request.SlotDateTime);
            return StatusCode(500, new { success = false, message = "An error occurred while booking the slot" });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Cancel([FromBody] CancelRequest request)
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return Unauthorized(new { success = false, message = "User not authenticated" });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            return Unauthorized(new { success = false, message = "User not found" });
        }

        var booking = await _context.Bookings.FindAsync(request.BookingId);
        if (booking == null)
        {
            return NotFound(new { success = false, message = "Booking not found" });
        }

        if (booking.UserId != user.Id)
        {
            return StatusCode(403, new { success = false, message = "You can only cancel your own bookings" });
        }

        // Validate: Cannot cancel past bookings
        if (booking.SlotDateTime <= DateTime.UtcNow)
        {
            return BadRequest(new { success = false, message = "Cannot cancel past bookings" });
        }

        try
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            _logger.LogInformation("User {Email} cancelled booking {BookingId}", user.Email, request.BookingId);
            return Ok(new { success = true, message = "Booking canceled successfully!" });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict when cancelling booking {BookingId}", request.BookingId);
            return Conflict(new { success = false, message = "Booking no longer exists" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error cancelling booking {BookingId}", request.BookingId);
            return StatusCode(500, new { success = false, message = "An error occurred while canceling the booking" });
        }
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }

    private string FormatTime(TimeSpan time)
    {
        if (_settings.TimeDisplayFormat == "12-hour")
        {
            var hour = time.Hours;
            var minute = time.Minutes;
            var period = hour >= 12 ? "PM" : "AM";
            hour = hour == 0 ? 12 : (hour > 12 ? hour - 12 : hour);
            return $"{hour}:{minute:D2} {period}";
        }
        else
        {
            return $"{time.Hours:D2}:{time.Minutes:D2}";
        }
    }
}

// Request DTOs
public class BookingRequest
{
    public DateTime SlotDateTime { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public class CancelRequest
{
    public int BookingId { get; set; }
}
