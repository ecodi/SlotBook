using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SlotBook.IntegrationTests.Fixtures;
using SlotBook.IntegrationTests.Helpers;

namespace SlotBook.IntegrationTests.Tests;

public class EdgeCaseIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Test_MultiTab_OneBookingPerDay_EnforcedAcrossSessions()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-multitab",
            "multitab@example.com",
            "MultiTab User"
        );


        // Create two clients simulating two browser tabs
        var client1 = CreateAuthenticatedClient("test-multitab", "multitab@example.com", "MultiTab User");

        var client2 = CreateAuthenticatedClient("test-multitab", "multitab@example.com", "MultiTab User");

        var monday = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday);
        var slot1 = monday.AddHours(9); // 09:00
        var slot2 = monday.AddHours(10); // 10:00

        // Act - Client1 books first slot
        var response1 = await client1.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = slot1,
            IdempotencyKey = Guid.NewGuid()
        });

        response1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act - Client2 attempts second slot on same day
        var response2 = await client2.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = slot2,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response2.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response2.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
        result.Message.Should().Contain("already have");
    }

    [Fact]
    public async Task Test_BookingAtMidnight_DateBoundary()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-midnight",
            "midnight@example.com",
            "Midnight User"
        );

        // Book a slot at midnight (00:00) - assuming working hours allow it
        // This test may need adjustment based on actual working hours config
        var monday = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday);
        var midnightSlot = new DateTime(monday.Year, monday.Month, monday.Day, 0, 0, 0, DateTimeKind.Utc);

        await Seeder.SeedBookingAsync(user.Id, midnightSlot);

var client = CreateAuthenticatedClient(
            "test-midnight",
            "midnight@example.com",
            "Midnight User"
        );

        // Act - Try to book another slot on the same day
        var anotherSlot = midnightSlot.AddHours(9);

        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = anotherSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert - Should be rejected (one booking per day)
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Message.Should().Contain("already have");
    }

    [Fact]
    public async Task Test_MaxConcurrentUsers_10Simultaneous()
    {
        // Arrange
        var users = new List<(string googleId, string email, string name)>();
        for (int i = 1; i <= 10; i++)
        {
            var user = await Seeder.SeedUserAsync(
                $"concurrent-user-{i}",
                $"concurrent{i}@example.com",
                $"Concurrent User {i}"
            );
            users.Add(($"concurrent-user-{i}", $"concurrent{i}@example.com", $"Concurrent User {i}"));
        }


        var tasks = new List<Task<HttpResponseMessage>>();

        // Act - Each user books a different slot simultaneously
        var monday = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday);

        for (int i = 0; i < 10; i++)
        {
            var userData = users[i];
            var client = CreateAuthenticatedClient(userData.googleId, userData.email, userData.name);

            // Each user books a different day to avoid conflicts
            var slotDateTime = monday.AddDays(i % 5).AddHours(9 + (i / 5) * 2); // Distribute across days and times

            var task = client.PostAsJsonAsync("/Calendar/Book", new
            {
                SlotDateTime = slotDateTime,
                IdempotencyKey = Guid.NewGuid()
            });

            tasks.Add(task);
        }

        var responses = await Task.WhenAll(tasks);

        // Assert - All should succeed (different slots)
        foreach (var response in responses)
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var bookingCount = await Seeder.GetBookingCountAsync();
        bookingCount.Should().Be(10);
    }

    [Fact]
    public async Task Test_TimezoneBehavior_AllOperationsInUTC()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-timezone",
            "timezone@example.com",
            "Timezone User"
        );

        var utcSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);

        // Ensure the DateTime is explicitly UTC
        utcSlot = DateTime.SpecifyKind(utcSlot, DateTimeKind.Utc);

var client = CreateAuthenticatedClient(
            "test-timezone",
            "timezone@example.com",
            "Timezone User"
        );

        // Act - Book slot
        var bookResponse = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = utcSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        bookResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var bookResult = await bookResponse.Content.ReadFromJsonAsync<BookingResponse>();

        // Assert - Verify stored as UTC in database
        var booking = await Seeder.GetBookingAsync(bookResult!.BookingId!.Value);
        booking.Should().NotBeNull();
        booking!.SlotDateTime.Kind.Should().Be(DateTimeKind.Utc);
        booking.SlotDateTime.Should().Be(utcSlot);

        // Act - Get slot status
        var statusResponse = await client.GetAsync($"/Calendar/GetSlotStatus?slotDateTime={utcSlot:O}");
        statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var statusResult = await statusResponse.Content.ReadFromJsonAsync<SlotStatusResponse>();
        statusResult!.Status.Should().Be("myBooking");
    }

    private DateTime GetNextWeekday(DateTime start, DayOfWeek day)
    {
        int daysToAdd = ((int)day - (int)start.DayOfWeek + 7) % 7;
        if (daysToAdd == 0) daysToAdd = 7;
        return new DateTime(start.Year, start.Month, start.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(daysToAdd);
    }

    private class BookingResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? BookingId { get; set; }
    }

    private class SlotStatusResponse
    {
        public bool Success { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? BookingId { get; set; }
        public bool IsMyBooking { get; set; }
    }
}
