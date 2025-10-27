using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public class FutureDateSpecification : IBookingSpecification
{
    public ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime)
    {
        if (booking.SlotDateTime <= currentTime)
        {
            return ValidationResult.Fail("Cannot book slots in the past or current time");
        }
        
        return ValidationResult.Success();
    }
}
