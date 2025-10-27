using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SlotBook.IntegrationTests.Fixtures;
using SlotBook.IntegrationTests.Helpers;

namespace SlotBook.IntegrationTests.Tests;

public class SlotStatusIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Test_GetSlotStatus_Available_NoBooking()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-status-available",
            "statusavailable@example.com",
            "Status Available User"
        );

var client = CreateAuthenticatedClient(
            "test-status-available",
            "statusavailable@example.com",
            "Status Available User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);

        // Act
        var response = await client.GetAsync($"/Calendar/GetSlotStatus?slotDateTime={futureSlot:O}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SlotStatusResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Status.Should().Be("available");
        result.IsMyBooking.Should().BeFalse();
        result.BookingId.Should().BeNull();
    }

    [Fact]
    public async Task Test_GetSlotStatus_MyBooking_OwnSlot()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-status-mybooking",
            "statusmybooking@example.com",
            "Status MyBooking User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user.Id, futureSlot);

var client = CreateAuthenticatedClient(
            "test-status-mybooking",
            "statusmybooking@example.com",
            "Status MyBooking User"
        );

        // Act
        var response = await client.GetAsync($"/Calendar/GetSlotStatus?slotDateTime={futureSlot:O}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SlotStatusResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Status.Should().Be("myBooking");
        result.IsMyBooking.Should().BeTrue();
        result.BookingId.Should().Be(booking.Id);
    }

    [Fact]
    public async Task Test_GetSlotStatus_Taken_OtherUsersSlot()
    {
        // Arrange
        var user1 = await Seeder.SeedUserAsync("user1", "user1@example.com", "User 1");
        var user2 = await Seeder.SeedUserAsync("user2", "user2@example.com", "User 2");

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var booking = await Seeder.SeedBookingAsync(user1.Id, futureSlot);


        var client = CreateAuthenticatedClient("user2", "user2@example.com", "User 2");

        // Act
        var response = await client.GetAsync($"/Calendar/GetSlotStatus?slotDateTime={futureSlot:O}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SlotStatusResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.Status.Should().Be("taken");
        result.IsMyBooking.Should().BeFalse();
        result.BookingId.Should().Be(booking.Id);
    }

    [Fact]
    public async Task Test_GetSlotStatus_Unauthorized_NoAuthentication()
    {
        // Arrange
        var client = Factory.CreateClient();

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);

        // Act
        var response = await client.GetAsync($"/Calendar/GetSlotStatus?slotDateTime={futureSlot:O}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private DateTime GetNextWeekday(DateTime start, DayOfWeek day)
    {
        int daysToAdd = ((int)day - (int)start.DayOfWeek + 7) % 7;
        if (daysToAdd == 0) daysToAdd = 7;
        return new DateTime(start.Year, start.Month, start.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(daysToAdd);
    }

    private class SlotStatusResponse
    {
        public bool Success { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? BookingId { get; set; }
        public bool IsMyBooking { get; set; }
    }
}
