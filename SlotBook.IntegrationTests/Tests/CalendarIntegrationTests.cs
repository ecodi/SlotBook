using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using SlotBook.IntegrationTests.Fixtures;
using SlotBook.IntegrationTests.Helpers;
using SlotBook.Models.ViewModels;

namespace SlotBook.IntegrationTests.Tests;

public class CalendarIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Test_CalendarIndex_DisplaysCurrentWeek_DefaultView()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-calendar-user",
            "calendar@example.com",
            "Calendar User"
        );

var client = CreateAuthenticatedClient(
            "test-calendar-user",
            "calendar@example.com",
            "Calendar User"
        );

        // Act
        var response = await client.GetAsync("/Calendar?weekOffset=0");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Monday");
        content.Should().Contain("Tuesday");
        content.Should().Contain("Wednesday");
        content.Should().Contain("Thursday");
        content.Should().Contain("Friday");
    }

    [Fact]
    public async Task Test_CalendarIndex_NavigateFutureWeeks()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-nav-future",
            "navfuture@example.com",
            "Nav Future User"
        );

var client = CreateAuthenticatedClient(
            "test-nav-future",
            "navfuture@example.com",
            "Nav Future User"
        );

        // Act & Assert - Week 1
        var response1 = await client.GetAsync("/Calendar?weekOffset=1");
        response1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act & Assert - Week 5
        var response5 = await client.GetAsync("/Calendar?weekOffset=5");
        response5.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act & Assert - Week 12 (maximum)
        var response12 = await client.GetAsync("/Calendar?weekOffset=12");
        response12.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Test_CalendarIndex_NavigatePastWeeks()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-nav-past",
            "navpast@example.com",
            "Nav Past User"
        );

var client = CreateAuthenticatedClient(
            "test-nav-past",
            "navpast@example.com",
            "Nav Past User"
        );

        // Act & Assert - Previous week
        var response1 = await client.GetAsync("/Calendar?weekOffset=-1");
        response1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act & Assert - 4 weeks ago
        var response4 = await client.GetAsync("/Calendar?weekOffset=-4");
        response4.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Test_CalendarIndex_ShowsUserBookingsAsGreen()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-mybooking",
            "mybooking@example.com",
            "My Booking User"
        );

        // Seed a booking for next Monday at 09:00
        var nextMonday = GetNextWeekday(DateTime.UtcNow, DayOfWeek.Monday);
        var bookingDateTime = new DateTime(nextMonday.Year, nextMonday.Month, nextMonday.Day, 9, 0, 0, DateTimeKind.Utc);
        await Seeder.SeedBookingAsync(user.Id, bookingDateTime);

var client = CreateAuthenticatedClient(
            "test-mybooking",
            "mybooking@example.com",
            "My Booking User"
        );

        // Act
        var response = await client.GetAsync("/Calendar?weekOffset=1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        // Content should contain indicators of user's own booking
        var hasMyBooking = content.Contains("myBooking") || content.Contains("my-booking");
        hasMyBooking.Should().BeTrue();
    }

    [Fact]
    public async Task Test_CalendarIndex_ShowsOtherBookingsAsGray()
    {
        // Arrange
        var user1 = await Seeder.SeedUserAsync(
            "test-user1",
            "user1@example.com",
            "User 1"
        );

        var user2 = await Seeder.SeedUserAsync(
            "test-user2",
            "user2@example.com",
            "User 2"
        );

        // User1 books a slot
        var nextMonday = GetNextWeekday(DateTime.UtcNow, DayOfWeek.Monday);
        var bookingDateTime = new DateTime(nextMonday.Year, nextMonday.Month, nextMonday.Day, 9, 0, 0, DateTimeKind.Utc);
        await Seeder.SeedBookingAsync(user1.Id, bookingDateTime);


        var client = CreateAuthenticatedClient(
            "test-user2",
            "user2@example.com",
            "User 2"
        );

        // Act
        var response = await client.GetAsync("/Calendar?weekOffset=1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        // Content should contain indicators of taken slots
        var hasTaken = content.Contains("taken") || content.Contains("booked");
        hasTaken.Should().BeTrue();
    }

    [Fact]
    public async Task Test_CalendarIndex_ShowsAvailableSlotsAsWhite()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-available",
            "available@example.com",
            "Available User"
        );

var client = CreateAuthenticatedClient(
            "test-available",
            "available@example.com",
            "Available User"
        );

        // Act - View calendar with no bookings
        var response = await client.GetAsync("/Calendar?weekOffset=1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        // Content should contain indicators of available slots
        var hasAvailable = content.Contains("available") || content.Contains("slot");
        hasAvailable.Should().BeTrue();
    }

    private DateTime GetNextWeekday(DateTime start, DayOfWeek day)
    {
        int daysToAdd = ((int)day - (int)start.DayOfWeek + 7) % 7;
        if (daysToAdd == 0) daysToAdd = 7; // Next occurrence
        return start.AddDays(daysToAdd);
    }
}
