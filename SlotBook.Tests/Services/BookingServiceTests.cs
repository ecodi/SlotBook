using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Services;
using SlotBook.Services.Specifications;

namespace SlotBook.Tests.Services;

public class BookingServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<BookingService>> _loggerMock;
    private readonly IOptions<BookingSettings> _settings;
    private readonly List<IBookingSpecification> _specifications;
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options);

        _loggerMock = new Mock<ILogger<BookingService>>();

        _settings = Options.Create(new BookingSettings
        {
            SlotLengthMinutes = 30,
            WorkingHours = new Configuration.WorkingHoursSettings { StartTime = "09:00", EndTime = "17:00" },
            WorkingDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" },
            MaxWeeksInFuture = 12,
            TimeDisplayFormat = "24-hour"
        });

        _specifications = new List<IBookingSpecification>
        {
            new FutureDateSpecification(),
            new BookingWindowSpecification(),
            new WorkingHoursSpecification(),
            new WorkingDaysSpecification(),
            new SlotAlignmentSpecification()
        };

        _service = new BookingService(_context, _loggerMock.Object, _settings, _specifications);
    }

    [Fact]
    public async Task CreateBookingAsync_ValidBooking_ReturnsSuccess()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(10); // Tomorrow at 10:00
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.BookingId);
        Assert.Equal("Slot booked successfully!", result.Message);

        var booking = await _context.Bookings.FirstOrDefaultAsync();
        Assert.NotNull(booking);
        Assert.Equal(user.Id, booking.UserId);
        Assert.Equal(slotDateTime, booking.SlotDateTime);
        Assert.Equal(idempotencyKey, booking.IdempotencyKey);
    }

    [Fact]
    public async Task CreateBookingAsync_IdempotentRequest_ReturnsSameBookingId()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        var idempotencyKey = Guid.NewGuid();

        var firstResult = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Act - Same idempotency key
        var secondResult = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.True(secondResult.Success);
        Assert.Equal(firstResult.BookingId, secondResult.BookingId);
        Assert.Equal(1, await _context.Bookings.CountAsync()); // Only one booking created
    }

    [Fact]
    public async Task CreateBookingAsync_PastDateTime_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.AddHours(-1); // Past time
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("Cannot book slots in the past", result.Message);
    }

    [Fact]
    public async Task CreateBookingAsync_BeyondMaxWeeks_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.AddDays(7 * 13).AddHours(10); // 13 weeks ahead
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("beyond 12 weeks", result.Message);
    }

    [Fact]
    public async Task CreateBookingAsync_OutsideWorkingHours_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(18); // 18:00 (outside 09:00-17:00)
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("outside working hours", result.Message);
    }

    [Fact]
    public async Task CreateBookingAsync_NonWorkingDay_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Find next Saturday
        var nextSaturday = DateTime.UtcNow.Date;
        while (nextSaturday.DayOfWeek != DayOfWeek.Saturday)
        {
            nextSaturday = nextSaturday.AddDays(1);
        }
        var slotDateTime = nextSaturday.AddHours(10);
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("non-working day", result.Message);
    }

    [Fact]
    public async Task CreateBookingAsync_MisalignedSlot_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(10).AddMinutes(15); // 10:15 (not aligned to 30 min)
        var idempotencyKey = Guid.NewGuid();

        // Act
        var result = await _service.CreateBookingAsync(user.Id, slotDateTime, idempotencyKey);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("must align with 30-minute intervals", result.Message);
    }

    [Fact]
    public async Task CreateBookingAsync_ExistingBookingSameDay_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var date = DateTime.UtcNow.Date.AddDays(1);
        var firstSlot = date.AddHours(10);
        var secondSlot = date.AddHours(14);

        await _service.CreateBookingAsync(user.Id, firstSlot, Guid.NewGuid());

        // Act - Try to book another slot on the same day
        var result = await _service.CreateBookingAsync(user.Id, secondSlot, Guid.NewGuid());

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("already have a booking on this day", result.Message);
    }

    [Fact]
    public async Task CancelBookingAsync_ValidCancellation_ReturnsSuccess()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var slotDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        var booking = new Booking
        {
            UserId = user.Id,
            SlotDateTime = slotDateTime,
            IdempotencyKey = Guid.NewGuid()
        };
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CancelBookingAsync(user.Id, booking.Id);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Booking canceled successfully!", result.Message);
        Assert.Equal(0, await _context.Bookings.CountAsync());
    }

    [Fact]
    public async Task CancelBookingAsync_NonExistentBooking_ReturnsNotFoundError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CancelBookingAsync(user.Id, 999);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.NotFound, result.ErrorType);
        Assert.Contains("Booking not found", result.Message);
    }

    [Fact]
    public async Task CancelBookingAsync_WrongUser_ReturnsUnauthorizedError()
    {
        // Arrange
        var user1 = new User { GoogleId = "test-123", Email = "user1@example.com", Name = "User 1" };
        var user2 = new User { GoogleId = "test-456", Email = "user2@example.com", Name = "User 2" };
        _context.Users.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        var booking = new Booking
        {
            UserId = user1.Id,
            SlotDateTime = DateTime.UtcNow.AddDays(1),
            IdempotencyKey = Guid.NewGuid()
        };
        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        // Act - User 2 tries to cancel User 1's booking
        var result = await _service.CancelBookingAsync(user2.Id, booking.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Unauthorized, result.ErrorType);
        Assert.Contains("can only cancel your own bookings", result.Message);
    }

    [Fact]
    public async Task CancelBookingAsync_PastBooking_ReturnsValidationError()
    {
        // Arrange
        var user = new User { GoogleId = "test-123", Email = "test@example.com", Name = "Test User" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var pastBooking = new Booking
        {
            UserId = user.Id,
            SlotDateTime = DateTime.UtcNow.AddHours(-1), // Past booking
            IdempotencyKey = Guid.NewGuid()
        };
        _context.Bookings.Add(pastBooking);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CancelBookingAsync(user.Id, pastBooking.Id);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(BookingErrorType.Validation, result.ErrorType);
        Assert.Contains("Cannot cancel past bookings", result.Message);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
