using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Models.ViewModels;
using SlotBook.Services;

namespace SlotBook.Tests.Services;

public class CalendarServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly IOptions<BookingSettings> _settings;
    private readonly CalendarService _service;

    public CalendarServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options);

        _settings = Options.Create(new BookingSettings
        {
            SlotLengthMinutes = 30,
            WorkingHours = new Configuration.WorkingHoursSettings { StartTime = "09:00", EndTime = "17:00" },
            WorkingDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" },
            MaxWeeksInFuture = 12,
            TimeDisplayFormat = "24-hour"
        });

        _service = new CalendarService(_context, _settings, new TwentyFourHourTimeFormatter());
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_CurrentWeek_ReturnsCorrectViewModel()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 0);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(7, result.Days.Count);
        Assert.True(result.CanNavigatePrevious);
        Assert.True(result.CanNavigateNext);
        Assert.Equal(0, result.CurrentWeekOffset);
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_MaxWeeksInFuture_DisablesNextNavigation()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 12);

        // Assert
        Assert.False(result.CanNavigateNext);
        Assert.True(result.CanNavigatePrevious);
        Assert.Equal(12, result.CurrentWeekOffset);
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_WorkingDays_GeneratesCorrectSlots()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 0);

        // Assert
        var workingDays = result.Days.Where(d => d.IsWorkingDay).ToList();
        foreach (var day in workingDays)
        {
            Assert.NotEmpty(day.Slots);
            // Expected slots: 09:00, 09:30, 10:00, ..., 16:30 (16 slots)
            Assert.Equal(16, day.Slots.Count);
        }

        var nonWorkingDays = result.Days.Where(d => !d.IsWorkingDay).ToList();
        foreach (var day in nonWorkingDays)
        {
            Assert.Empty(day.Slots);
        }
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_UserBooking_MarksSlotAsMyBooking()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var nextMonday = GetNextMonday();
        var bookingTime = nextMonday.AddHours(10); // 10:00 AM on next Monday

        var booking = new Booking
        {
            UserId = user.Id,
            SlotDateTime = bookingTime,
            IdempotencyKey = Guid.NewGuid()
        };
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        // Act - Get the week containing the booking
        var weekOffset = (int)((nextMonday - GetStartOfWeek(DateTime.UtcNow.Date)).TotalDays / 7);
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset);

        // Assert
        var monday = result.Days.First(d => d.DayName == "Monday");
        var slot = monday.Slots.FirstOrDefault(s => s.SlotDateTime == bookingTime);

        Assert.NotNull(slot);
        Assert.Equal(SlotStatus.MyBooking, slot.Status);
        Assert.Equal(booking.Id, slot.BookingId);
        Assert.True(slot.IsClickable);
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_OtherUserBooking_MarksSlotAsTaken()
    {
        // Arrange
        var user1 = new User { GoogleId = "test-123", Email = "user1@example.com", Name = "User 1" };
        var user2 = new User { GoogleId = "test-456", Email = "user2@example.com", Name = "User 2" };
        _context.Users.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        var nextMonday = GetNextMonday();
        var bookingTime = nextMonday.AddHours(10);

        var booking = new Booking
        {
            UserId = user1.Id,
            SlotDateTime = bookingTime,
            IdempotencyKey = Guid.NewGuid()
        };
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        // Act - Get calendar for user2
        var weekOffset = (int)((nextMonday - GetStartOfWeek(DateTime.UtcNow.Date)).TotalDays / 7);
        var result = await _service.BuildWeeklyCalendarAsync(user2.Id, weekOffset);

        // Assert
        var monday = result.Days.First(d => d.DayName == "Monday");
        var slot = monday.Slots.FirstOrDefault(s => s.SlotDateTime == bookingTime);

        Assert.NotNull(slot);
        Assert.Equal(SlotStatus.Taken, slot.Status);
        Assert.Null(slot.BookingId);
        Assert.False(slot.IsClickable);
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_PastSlots_MarkedAsDisabled()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act - Get current week
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 0);

        // Assert
        var today = result.Days.FirstOrDefault(d => d.IsToday);
        if (today != null && today.IsWorkingDay)
        {
            var currentHour = DateTime.UtcNow.Hour;
            var pastSlots = today.Slots.Where(s => s.SlotDateTime <= DateTime.UtcNow).ToList();

            foreach (var slot in pastSlots)
            {
                Assert.Equal(SlotStatus.Disabled, slot.Status);
                Assert.False(slot.IsClickable);
            }
        }
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_TwelveHourFormat_FormatsTimesCorrectly()
    {
        // Arrange
        var settings = Options.Create(new BookingSettings
        {
            SlotLengthMinutes = 30,
            WorkingHours = new Configuration.WorkingHoursSettings { StartTime = "09:00", EndTime = "17:00" },
            WorkingDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" },
            MaxWeeksInFuture = 12,
            TimeDisplayFormat = "12-hour"
        });

        var service = new CalendarService(_context, settings, new TwelveHourTimeFormatter());

        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 1);

        // Assert
        var workingDay = result.Days.First(d => d.IsWorkingDay);
        Assert.Contains(workingDay.Slots, s => s.DisplayTime.Contains("AM"));
        Assert.Contains(workingDay.Slots, s => s.DisplayTime.Contains("PM"));

        var firstSlot = workingDay.Slots.First();
        Assert.Equal("9:00 AM", firstSlot.DisplayTime);
    }

    [Fact]
    public async Task BuildWeeklyCalendarAsync_ExceedsMaxWeeks_ConstrainsOffset()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act - Try to go 15 weeks ahead (exceeds max of 12)
        var result = await _service.BuildWeeklyCalendarAsync(user.Id, weekOffset: 15);

        // Assert
        Assert.Equal(12, result.CurrentWeekOffset); // Should be constrained to 12
        Assert.False(result.CanNavigateNext);
    }

    private DateTime GetNextMonday()
    {
        var today = DateTime.UtcNow.Date;
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        if (daysUntilMonday == 0) daysUntilMonday = 7; // If today is Monday, get next Monday
        return today.AddDays(daysUntilMonday);
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
