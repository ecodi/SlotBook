using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SlotBook.Models;
using System.Security.Claims;

namespace SlotBook.Controllers;

[Authorize]
public class CalendarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CalendarController> _logger;

    // PoC constants
    private const int SlotLengthMinutes = 30;
    private const int WorkingHoursStart = 9; // 9 AM
    private const int WorkingHoursEnd = 17; // 5 PM

    public CalendarController(ApplicationDbContext context, ILogger<CalendarController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return RedirectToAction("Login", "Auth");
        }

        var user = await _context.Users
            .Include(u => u.Bookings)
            .FirstOrDefaultAsync(u => u.GoogleId == googleId);

        if (user == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        // Get current week's bookings
        var startOfWeek = GetStartOfWeek(DateTime.Now);
        var endOfWeek = startOfWeek.AddDays(7);

        var allBookings = await _context.Bookings
            .Include(b => b.User)
            .Where(b => b.SlotDateTime >= startOfWeek && b.SlotDateTime < endOfWeek)
            .ToListAsync();

        var viewModel = new CalendarViewModel
        {
            CurrentUser = user,
            StartOfWeek = startOfWeek,
            AllBookings = allBookings,
            TimeSlots = GenerateTimeSlots()
        };

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookingRequest request)
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return Json(new { success = false, message = "User not authenticated" });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            return Json(new { success = false, message = "User not found" });
        }

        // Validate: No bookings on current or past days
        if (request.SlotDateTime.Date <= DateTime.Now.Date)
        {
            return Json(new { success = false, message = "Cannot book slots on current or past days" });
        }

        // Validate: 1 booking per user per day
        var bookingDate = request.SlotDateTime.Date;
        var existingBookingForDay = await _context.Bookings
            .AnyAsync(b => b.UserId == user.Id && b.SlotDateTime.Date == bookingDate);

        if (existingBookingForDay)
        {
            return Json(new { success = false, message = "You already have a booking on this day" });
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
            return Json(new { success = true, message = "Slot booked successfully", bookingId = booking.Id });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Failed to book slot at {DateTime}", request.SlotDateTime);
            return Json(new { success = false, message = "This slot is already taken" });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Cancel([FromBody] CancelRequest request)
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return Json(new { success = false, message = "User not authenticated" });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            return Json(new { success = false, message = "User not found" });
        }

        var booking = await _context.Bookings.FindAsync(request.BookingId);
        if (booking == null)
        {
            return Json(new { success = false, message = "Booking not found" });
        }

        if (booking.UserId != user.Id)
        {
            return Json(new { success = false, message = "You can only cancel your own bookings" });
        }

        try
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            _logger.LogInformation("User {Email} cancelled booking {BookingId}", user.Email, request.BookingId);
            return Json(new { success = true, message = "Booking cancelled successfully" });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict when cancelling booking {BookingId}", request.BookingId);
            return Json(new { success = false, message = "This booking has already been modified" });
        }
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }

    private List<TimeSpan> GenerateTimeSlots()
    {
        var slots = new List<TimeSpan>();
        for (int hour = WorkingHoursStart; hour < WorkingHoursEnd; hour++)
        {
            slots.Add(new TimeSpan(hour, 0, 0));
            slots.Add(new TimeSpan(hour, 30, 0));
        }
        return slots;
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

// View Model
public class CalendarViewModel
{
    public User CurrentUser { get; set; } = null!;
    public DateTime StartOfWeek { get; set; }
    public List<Booking> AllBookings { get; set; } = new();
    public List<TimeSpan> TimeSlots { get; set; } = new();
}
