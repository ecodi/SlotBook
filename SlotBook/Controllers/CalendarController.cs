using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SlotBook.Models;
using SlotBook.Services;
using System.Security.Claims;

namespace SlotBook.Controllers;

[Authorize]
public class CalendarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CalendarController> _logger;
    private readonly ICalendarService _calendarService;
    private readonly IBookingService _bookingService;

    public CalendarController(
        ApplicationDbContext context,
        ILogger<CalendarController> logger,
        ICalendarService calendarService,
        IBookingService bookingService)
    {
        _context = context;
        _logger = logger;
        _calendarService = calendarService;
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int weekOffset = 0)
    {
        var user = await GetAuthenticatedUserAsync();
        if (user == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var viewModel = await _calendarService.BuildWeeklyCalendarAsync(user.Id, weekOffset);
        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookingRequest request)
    {
        var user = await GetAuthenticatedUserAsync();
        if (user == null)
        {
            return Unauthorized(new { success = false, message = "User not authenticated" });
        }

        var result = await _bookingService.CreateBookingAsync(user.Id, request.SlotDateTime, request.IdempotencyKey);

        return result.ErrorType switch
        {
            BookingErrorType.Validation => BadRequest(new { success = result.Success, message = result.Message }),
            BookingErrorType.Conflict => Conflict(new { success = result.Success, message = result.Message }),
            BookingErrorType.ServerError => StatusCode(500, new { success = result.Success, message = result.Message }),
            _ => Ok(new { success = result.Success, message = result.Message, bookingId = result.BookingId })
        };
    }

    [HttpPost]
    public async Task<IActionResult> Cancel([FromBody] CancelRequest request)
    {
        var user = await GetAuthenticatedUserAsync();
        if (user == null)
        {
            return Unauthorized(new { success = false, message = "User not authenticated" });
        }

        var result = await _bookingService.CancelBookingAsync(user.Id, request.BookingId);

        return result.ErrorType switch
        {
            BookingErrorType.NotFound => NotFound(new { success = result.Success, message = result.Message }),
            BookingErrorType.Unauthorized => StatusCode(403, new { success = result.Success, message = result.Message }),
            BookingErrorType.Validation => BadRequest(new { success = result.Success, message = result.Message }),
            BookingErrorType.Conflict => Conflict(new { success = result.Success, message = result.Message }),
            BookingErrorType.ServerError => StatusCode(500, new { success = result.Success, message = result.Message }),
            _ => Ok(new { success = result.Success, message = result.Message })
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetSlotStatus(DateTime slotDateTime)
    {
        var user = await GetAuthenticatedUserAsync();
        if (user == null)
        {
            return Unauthorized(new { success = false, message = "User not authenticated" });
        }

        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.SlotDateTime == slotDateTime);

        if (booking == null)
        {
            return Ok(new
            {
                success = true,
                status = "available",
                bookingId = (int?)null,
                isMyBooking = false
            });
        }

        return Ok(new
        {
            success = true,
            status = booking.UserId == user.Id ? "myBooking" : "taken",
            bookingId = booking.Id,
            isMyBooking = booking.UserId == user.Id
        });
    }

    private async Task<User?> GetAuthenticatedUserAsync()
    {
        var googleId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(googleId))
        {
            return null;
        }

        return await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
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
