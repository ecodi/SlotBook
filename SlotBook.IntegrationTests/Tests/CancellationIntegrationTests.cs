using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SlotBook.IntegrationTests.Fixtures;
using SlotBook.IntegrationTests.Helpers;

namespace SlotBook.IntegrationTests.Tests;

public class CancellationIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Test_CancelBooking_Success_OwnFutureBooking()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-cancel-success",
            "cancelsuccess@example.com",
            "Cancel Success User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user.Id, futureSlot);

var client = CreateAuthenticatedClient(
            "test-cancel-success",
            "cancelsuccess@example.com",
            "Cancel Success User"
        );

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = booking.Id
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<CancelResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();

        // Verify deleted from database
        var deletedBooking = await Seeder.GetBookingAsync(booking.Id);
        deletedBooking.Should().BeNull();
    }

    [Fact]
    public async Task Test_CancelBooking_NotFound_InvalidBookingId()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-cancel-notfound",
            "cancelnotfound@example.com",
            "Cancel NotFound User"
        );

var client = CreateAuthenticatedClient(
            "test-cancel-notfound",
            "cancelnotfound@example.com",
            "Cancel NotFound User"
        );

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = 99999
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var result = await response.Content.ReadFromJsonAsync<CancelResponse>();
        result!.Success.Should().BeFalse();
        result.Message.Should().Contain("not found");
    }

    [Fact]
    public async Task Test_CancelBooking_Unauthorized_OtherUsersBooking()
    {
        // Arrange
        var user1 = await Seeder.SeedUserAsync("user1", "user1@example.com", "User 1");
        var user2 = await Seeder.SeedUserAsync("user2", "user2@example.com", "User 2");

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user1.Id, futureSlot);


        var client = CreateAuthenticatedClient( "user2", "user2@example.com", "User 2");

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = booking.Id
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var result = await response.Content.ReadFromJsonAsync<CancelResponse>();
        result!.Success.Should().BeFalse();
        result.Message.Should().Contain("your own");

        // Verify booking still exists
        var stillExists = await Seeder.GetBookingAsync(booking.Id);
        stillExists.Should().NotBeNull();
    }

    [Fact]
    public async Task Test_CancelBooking_Validation_PastBooking()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-cancel-past",
            "cancelpast@example.com",
            "Cancel Past User"
        );

        var pastSlot = DateTime.UtcNow.AddDays(-1);
        var booking = await Seeder.SeedBookingAsync(user.Id, pastSlot);

var client = CreateAuthenticatedClient(
            "test-cancel-past",
            "cancelpast@example.com",
            "Cancel Past User"
        );

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = booking.Id
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<CancelResponse>();
        result!.Success.Should().BeFalse();
        result.Message.Should().Contain("past");

        // Verify booking still exists
        var stillExists = await Seeder.GetBookingAsync(booking.Id);
        stillExists.Should().NotBeNull();
    }

    [Fact]
    public async Task Test_CancelBooking_Unauthorized_NoAuthentication()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-cancel-unauth",
            "cancelunauth@example.com",
            "Cancel Unauth User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user.Id, futureSlot);

        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = booking.Id
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Test_CancelBooking_SlotBecomesAvailableImmediately()
    {
        // Arrange
        var user1 = await Seeder.SeedUserAsync("user1", "user1@example.com", "User 1");
        var user2 = await Seeder.SeedUserAsync("user2", "user2@example.com", "User 2");

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user1.Id, futureSlot);


        var client1 = CreateAuthenticatedClient("user1", "user1@example.com", "User 1");

        var client2 = CreateAuthenticatedClient("user2", "user2@example.com", "User 2");

        // Act - User1 cancels booking
        var cancelResponse = await client1.PostAsJsonAsync("/Calendar/Cancel", new
        {
            BookingId = booking.Id
        });

        cancelResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act - User2 immediately books same slot
        var bookResponse = await client2.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = futureSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        bookResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var bookResult = await bookResponse.Content.ReadFromJsonAsync<BookResponse>();
        bookResult!.Success.Should().BeTrue();

        // Verify new booking exists
        var newBooking = await Seeder.GetBookingAsync(bookResult.BookingId!.Value);
        newBooking.Should().NotBeNull();
        newBooking!.UserId.Should().Be(user2.Id);
    }

    private DateTime GetNextWeekday(DateTime start, DayOfWeek day)
    {
        int daysToAdd = ((int)day - (int)start.DayOfWeek + 7) % 7;
        if (daysToAdd == 0) daysToAdd = 7;
        return new DateTime(start.Year, start.Month, start.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(daysToAdd);
    }

    private class CancelResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    private class BookResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? BookingId { get; set; }
    }
}
