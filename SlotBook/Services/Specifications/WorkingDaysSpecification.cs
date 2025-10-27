using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public class WorkingDaysSpecification : IBookingSpecification
{
    public ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime)
    {
        var dayName = booking.SlotDateTime.DayOfWeek.ToString();
        
        if (!settings.WorkingDays.Contains(dayName, StringComparer.OrdinalIgnoreCase))
        {
            return ValidationResult.Fail("Slot is on a non-working day");
        }
        
        return ValidationResult.Success();
    }
}
