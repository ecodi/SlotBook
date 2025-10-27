using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Services.Specifications;

namespace SlotBook.Tests.Services.Specifications;

public class FutureDateSpecificationTests
{
    [Fact]
    public void Validate_FutureDate_ReturnsSuccess()
    {
        // Arrange
        var spec = new FutureDateSpecification();
        var booking = new Booking { SlotDateTime = DateTime.UtcNow.AddHours(1), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings();

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_PastDate_ReturnsFail()
    {
        // Arrange
        var spec = new FutureDateSpecification();
        var booking = new Booking { SlotDateTime = DateTime.UtcNow.AddHours(-1), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings();

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("Cannot book slots in the past", result.ErrorMessage);
    }
}

public class BookingWindowSpecificationTests
{
    [Fact]
    public void Validate_WithinBookingWindow_ReturnsSuccess()
    {
        // Arrange
        var spec = new BookingWindowSpecification();
        var booking = new Booking { SlotDateTime = DateTime.UtcNow.AddDays(7 * 6), IdempotencyKey = Guid.NewGuid() }; // 6 weeks ahead
        var settings = new BookingSettings { MaxWeeksInFuture = 12 };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_BeyondBookingWindow_ReturnsFail()
    {
        // Arrange
        var spec = new BookingWindowSpecification();
        var booking = new Booking { SlotDateTime = DateTime.UtcNow.AddDays(7 * 13), IdempotencyKey = Guid.NewGuid() }; // 13 weeks ahead
        var settings = new BookingSettings { MaxWeeksInFuture = 12 };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("beyond 12 weeks", result.ErrorMessage);
    }
}

public class WorkingHoursSpecificationTests
{
    [Theory]
    [InlineData(9, 0)]
    [InlineData(12, 0)]
    [InlineData(16, 30)]
    public void Validate_WithinWorkingHours_ReturnsSuccess(int hour, int minute)
    {
        // Arrange
        var spec = new WorkingHoursSpecification();
        var date = DateTime.UtcNow.Date.AddDays(1);
        var booking = new Booking { SlotDateTime = date.AddHours(hour).AddMinutes(minute), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings
        {
            WorkingHours = new Configuration.WorkingHoursSettings { StartTime = "09:00", EndTime = "17:00" }
        };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(8, 30)]
    [InlineData(17, 0)]
    [InlineData(18, 0)]
    public void Validate_OutsideWorkingHours_ReturnsFail(int hour, int minute)
    {
        // Arrange
        var spec = new WorkingHoursSpecification();
        var date = DateTime.UtcNow.Date.AddDays(1);
        var booking = new Booking { SlotDateTime = date.AddHours(hour).AddMinutes(minute), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings
        {
            WorkingHours = new Configuration.WorkingHoursSettings { StartTime = "09:00", EndTime = "17:00" }
        };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("outside working hours", result.ErrorMessage);
    }
}

public class WorkingDaysSpecificationTests
{
    [Theory]
    [InlineData(DayOfWeek.Monday)]
    [InlineData(DayOfWeek.Tuesday)]
    [InlineData(DayOfWeek.Wednesday)]
    [InlineData(DayOfWeek.Thursday)]
    [InlineData(DayOfWeek.Friday)]
    public void Validate_WorkingDay_ReturnsSuccess(DayOfWeek dayOfWeek)
    {
        // Arrange
        var spec = new WorkingDaysSpecification();
        var date = GetNextDayOfWeek(dayOfWeek);
        var booking = new Booking { SlotDateTime = date.AddHours(10), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings
        {
            WorkingDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" }
        };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(DayOfWeek.Saturday)]
    [InlineData(DayOfWeek.Sunday)]
    public void Validate_NonWorkingDay_ReturnsFail(DayOfWeek dayOfWeek)
    {
        // Arrange
        var spec = new WorkingDaysSpecification();
        var date = GetNextDayOfWeek(dayOfWeek);
        var booking = new Booking { SlotDateTime = date.AddHours(10), IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings
        {
            WorkingDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" }
        };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("non-working day", result.ErrorMessage);
    }

    private DateTime GetNextDayOfWeek(DayOfWeek dayOfWeek)
    {
        var today = DateTime.UtcNow.Date;
        var daysUntil = ((int)dayOfWeek - (int)today.DayOfWeek + 7) % 7;
        if (daysUntil == 0) daysUntil = 7;
        return today.AddDays(daysUntil);
    }
}

public class SlotAlignmentSpecificationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    public void Validate_AlignedSlot_ReturnsSuccess(int minute)
    {
        // Arrange
        var spec = new SlotAlignmentSpecification();
        var date = DateTime.UtcNow.Date.AddDays(1).AddHours(10).AddMinutes(minute);
        var booking = new Booking { SlotDateTime = date, IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings { SlotLengthMinutes = 30 };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(45)]
    [InlineData(23)]
    public void Validate_MisalignedSlot_ReturnsFail(int minute)
    {
        // Arrange
        var spec = new SlotAlignmentSpecification();
        var date = DateTime.UtcNow.Date.AddDays(1).AddHours(10).AddMinutes(minute);
        var booking = new Booking { SlotDateTime = date, IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings { SlotLengthMinutes = 30 };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("must align with 30-minute intervals", result.ErrorMessage);
    }

    [Fact]
    public void Validate_SlotWithSeconds_ReturnsFail()
    {
        // Arrange
        var spec = new SlotAlignmentSpecification();
        var date = DateTime.UtcNow.Date.AddDays(1).AddHours(10).AddMinutes(0).AddSeconds(30);
        var booking = new Booking { SlotDateTime = date, IdempotencyKey = Guid.NewGuid() };
        var settings = new BookingSettings { SlotLengthMinutes = 30 };

        // Act
        var result = spec.Validate(booking, settings, DateTime.UtcNow);

        // Assert
        Assert.False(result.IsValid);
    }
}
