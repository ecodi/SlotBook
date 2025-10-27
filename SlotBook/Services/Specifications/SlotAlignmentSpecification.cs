using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public class SlotAlignmentSpecification : IBookingSpecification
{
    public ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime)
    {
        if (booking.SlotDateTime.Minute % settings.SlotLengthMinutes != 0 || booking.SlotDateTime.Second != 0)
        {
            return ValidationResult.Fail($"Invalid slot time (must align with {settings.SlotLengthMinutes}-minute intervals)");
        }
        
        return ValidationResult.Success();
    }
}
