using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public class BookingWindowSpecification : IBookingSpecification
{
    public ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime)
    {
        var maxFutureDate = currentTime.AddDays(7 * settings.MaxWeeksInFuture);
        
        if (booking.SlotDateTime > maxFutureDate)
        {
            return ValidationResult.Fail($"Cannot book slots beyond {settings.MaxWeeksInFuture} weeks in the future");
        }
        
        return ValidationResult.Success();
    }
}
