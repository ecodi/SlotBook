using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SlotBook.Models;

namespace SlotBook.IntegrationTests.Helpers;

public class DatabaseSeeder
{
    private readonly IServiceProvider _serviceProvider;

    public DatabaseSeeder(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<User> SeedUserAsync(string googleId, string email, string name)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var user = new User
        {
            GoogleId = googleId,
            Email = email,
            Name = name,
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = DateTime.UtcNow
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    public async Task<Booking> SeedBookingAsync(int userId, DateTime slotDateTime, Guid? idempotencyKey = null)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var booking = new Booking
        {
            UserId = userId,
            SlotDateTime = slotDateTime,
            IdempotencyKey = idempotencyKey ?? Guid.NewGuid()
        };

        context.Bookings.Add(booking);
        await context.SaveChangesAsync();

        return booking;
    }

    public async Task<List<Booking>> SeedBookingsForWeekAsync(int userId, DateTime weekStart)
    {
        var bookings = new List<Booking>();

        // Book one slot per working day in the week (Mon-Fri at 09:00)
        for (int i = 0; i < 5; i++)
        {
            var date = weekStart.AddDays(i);
            var slotDateTime = new DateTime(date.Year, date.Month, date.Day, 9, 0, 0, DateTimeKind.Utc);
            var booking = await SeedBookingAsync(userId, slotDateTime);
            bookings.Add(booking);
        }

        return bookings;
    }

    public async Task ClearDatabaseAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        context.Bookings.RemoveRange(context.Bookings);
        context.Users.RemoveRange(context.Users);
        await context.SaveChangesAsync();
    }

    public async Task<User?> GetUserByGoogleIdAsync(string googleId)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
    }

    public async Task<Booking?> GetBookingAsync(int bookingId)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Bookings.FindAsync(bookingId);
    }

    public async Task<int> GetBookingCountAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Bookings.CountAsync();
    }
}
