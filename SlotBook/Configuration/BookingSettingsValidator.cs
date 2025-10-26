using Microsoft.Extensions.Options;

namespace SlotBook.Configuration;

public class BookingSettingsValidator : IValidateOptions<BookingSettings>
{
    public ValidateOptionsResult Validate(string? name, BookingSettings options)
    {
        // Validate SlotLengthMinutes
        if (options.SlotLengthMinutes <= 0 || options.SlotLengthMinutes > 240)
        {
            return ValidateOptionsResult.Fail("Slot length must be between 1 and 240 minutes");
        }

        // Validate WorkingHours exists
        if (options.WorkingHours == null)
        {
            return ValidateOptionsResult.Fail("WorkingHours configuration is required");
        }

        // Validate StartTime format
        if (!TimeSpan.TryParse(options.WorkingHours.StartTime, out var startTime))
        {
            return ValidateOptionsResult.Fail("Invalid start time format (use HH:mm)");
        }

        // Validate EndTime format
        if (!TimeSpan.TryParse(options.WorkingHours.EndTime, out var endTime))
        {
            return ValidateOptionsResult.Fail("Invalid end time format (use HH:mm)");
        }

        // Validate EndTime > StartTime
        if (endTime <= startTime)
        {
            return ValidateOptionsResult.Fail("End time must be after start time");
        }

        // Validate WorkingDays
        if (options.WorkingDays == null || options.WorkingDays.Count == 0)
        {
            return ValidateOptionsResult.Fail("At least one working day must be specified");
        }

        // Validate day names
        var validDays = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        foreach (var day in options.WorkingDays)
        {
            if (!validDays.Contains(day, StringComparer.OrdinalIgnoreCase))
            {
                return ValidateOptionsResult.Fail($"Invalid day name in WorkingDays: {day}");
            }
        }

        // Validate TimeDisplayFormat
        if (options.TimeDisplayFormat != "12-hour" && options.TimeDisplayFormat != "24-hour")
        {
            return ValidateOptionsResult.Fail("TimeDisplayFormat must be '12-hour' or '24-hour'");
        }

        // Validate MaxWeeksInFuture
        if (options.MaxWeeksInFuture < 1 || options.MaxWeeksInFuture > 52)
        {
            return ValidateOptionsResult.Fail("MaxWeeksInFuture must be between 1 and 52 weeks");
        }

        return ValidateOptionsResult.Success;
    }
}
