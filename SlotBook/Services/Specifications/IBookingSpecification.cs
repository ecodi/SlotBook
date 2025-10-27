using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public interface IBookingSpecification
{
    ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime);
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    
    public static ValidationResult Success() => new() { IsValid = true };
    public static ValidationResult Fail(string message) => new() { IsValid = false, ErrorMessage = message };
}
