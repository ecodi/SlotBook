using SlotBook.Configuration;
using SlotBook.Models;

namespace SlotBook.Services.Specifications;

public class WorkingHoursSpecification : IBookingSpecification
{
    public ValidationResult Validate(Booking booking, BookingSettings settings, DateTime currentTime)
    {
        var startTime = TimeSpan.Parse(settings.WorkingHours.StartTime);
        var endTime = TimeSpan.Parse(settings.WorkingHours.EndTime);
        var slotTime = booking.SlotDateTime.TimeOfDay;
        
        if (slotTime < startTime || slotTime >= endTime)
        {
            return ValidationResult.Fail($"Slot is outside working hours ({settings.WorkingHours.StartTime} - {settings.WorkingHours.EndTime})");
        }
        
        return ValidationResult.Success();
    }
}
