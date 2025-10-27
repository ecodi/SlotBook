using SlotBook.Models;

namespace SlotBook.Services;

public interface IBookingService
{
    Task<BookingResult> CreateBookingAsync(int userId, DateTime slotDateTime, Guid idempotencyKey);
    Task<BookingResult> CancelBookingAsync(int userId, int bookingId);
}

public class BookingResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? BookingId { get; set; }
    public BookingErrorType? ErrorType { get; set; }
    
    public static BookingResult Ok(int bookingId, string message) => new()
    {
        Success = true,
        BookingId = bookingId,
        Message = message
    };
    
    public static BookingResult Fail(string message, BookingErrorType errorType) => new()
    {
        Success = false,
        Message = message,
        ErrorType = errorType
    };
}

public enum BookingErrorType
{
    Unauthorized,
    NotFound,
    Conflict,
    Validation,
    ServerError
}
