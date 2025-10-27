using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Services.Specifications;

namespace SlotBook.Services;

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BookingService> _logger;
    private readonly BookingSettings _settings;
    private readonly IEnumerable<IBookingSpecification> _specifications;

    public BookingService(
        ApplicationDbContext context,
        ILogger<BookingService> logger,
        IOptions<BookingSettings> settings,
        IEnumerable<IBookingSpecification> specifications)
    {
        _context = context;
        _logger = logger;
        _settings = settings.Value;
        _specifications = specifications;
    }

    public async Task<BookingResult> CreateBookingAsync(int userId, DateTime slotDateTime, Guid idempotencyKey)
    {
        // Idempotency check - return existing booking if found
        var existingBooking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.IdempotencyKey == idempotencyKey);

        if (existingBooking != null)
        {
            _logger.LogInformation("Idempotent booking request for key {Key}", idempotencyKey);
            return BookingResult.Ok(existingBooking.Id, "Slot booked successfully");
        }

        var booking = new Booking
        {
            UserId = userId,
            SlotDateTime = slotDateTime,
            IdempotencyKey = idempotencyKey
        };

        // Run all validation specifications
        var currentTime = DateTime.UtcNow;
        foreach (var specification in _specifications)
        {
            var validationResult = specification.Validate(booking, _settings, currentTime);
            if (!validationResult.IsValid)
            {
                return BookingResult.Fail(validationResult.ErrorMessage, BookingErrorType.Validation);
            }
        }

        // Check if user already booked this exact slot (idempotent behavior)
        var existingSlotBooking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.UserId == userId && b.SlotDateTime == slotDateTime);

        if (existingSlotBooking != null)
        {
            _logger.LogInformation("User {UserId} attempted to book already-booked slot at {DateTime}", userId, slotDateTime);
            return BookingResult.Ok(existingSlotBooking.Id, "You have already booked this slot");
        }

        // Check one booking per day constraint (different slot on same day)
        var bookingDate = slotDateTime.Date;
        var existingBookingForDay = await _context.Bookings
            .AnyAsync(b => b.UserId == userId && b.SlotDateTime.Date == bookingDate);

        if (existingBookingForDay)
        {
            return BookingResult.Fail("You already have a different booking on this day", BookingErrorType.Validation);
        }

        try
        {
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);
            _logger.LogInformation("User {Email} booked slot at {DateTime}", user?.Email, slotDateTime);
            
            return BookingResult.Ok(booking.Id, "Slot booked successfully!");
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict when booking slot at {DateTime}", slotDateTime);
            return BookingResult.Fail("This slot was just booked by another user", BookingErrorType.Conflict);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqliteEx)
        {
            _logger.LogWarning(ex, "Failed to book slot at {DateTime}", slotDateTime);

            if (sqliteEx.SqliteErrorCode == 19) // CONSTRAINT violation
            {
                if (sqliteEx.Message.Contains("SlotDateTime"))
                {
                    return BookingResult.Fail("This slot was just booked by another user", BookingErrorType.Conflict);
                }
                if (sqliteEx.Message.Contains("IdempotencyKey"))
                {
                    return BookingResult.Fail("Duplicate booking request detected", BookingErrorType.Conflict);
                }
            }

            return BookingResult.Fail("An error occurred while booking the slot", BookingErrorType.ServerError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error booking slot at {DateTime}", slotDateTime);
            return BookingResult.Fail("An error occurred while booking the slot", BookingErrorType.ServerError);
        }
    }

    public async Task<BookingResult> CancelBookingAsync(int userId, int bookingId)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        
        if (booking == null)
        {
            return BookingResult.Fail("Booking not found", BookingErrorType.NotFound);
        }

        if (booking.UserId != userId)
        {
            return BookingResult.Fail("You can only cancel your own bookings", BookingErrorType.Unauthorized);
        }

        // Validate: Cannot cancel past bookings
        if (booking.SlotDateTime <= DateTime.UtcNow)
        {
            return BookingResult.Fail("Cannot cancel past bookings", BookingErrorType.Validation);
        }

        try
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);
            _logger.LogInformation("User {Email} cancelled booking {BookingId}", user?.Email, bookingId);
            
            return BookingResult.Ok(bookingId, "Booking canceled successfully!");
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict when cancelling booking {BookingId}", bookingId);
            return BookingResult.Fail("Booking no longer exists", BookingErrorType.Conflict);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error cancelling booking {BookingId}", bookingId);
            return BookingResult.Fail("An error occurred while canceling the booking", BookingErrorType.ServerError);
        }
    }
}
