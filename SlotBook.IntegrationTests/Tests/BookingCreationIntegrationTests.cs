using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using SlotBook.IntegrationTests.Fixtures;
using SlotBook.IntegrationTests.Helpers;

namespace SlotBook.IntegrationTests.Tests;

public class BookingCreationIntegrationTests : IntegrationTestBase
{

    [Fact]
    public async Task Test_BookSlot_Success_AvailableSlot()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-book-success",
            "booksuccess@example.com",
            "Book Success User"
        );

        var client = CreateAuthenticatedClient(
            "test-book-success",
            "booksuccess@example.com",
            "Book Success User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var idempotencyKey = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = futureSlot,
            IdempotencyKey = idempotencyKey
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.BookingId.Should().NotBeNull();

        // Verify in database
        var booking = await Seeder.GetBookingAsync(result.BookingId!.Value);
        booking.Should().NotBeNull();
        booking!.UserId.Should().Be(user.Id);
        booking.SlotDateTime.Should().Be(futureSlot);
        booking.IdempotencyKey.Should().Be(idempotencyKey);
    }

    [Fact]
    public async Task Test_BookSlot_Idempotency_DuplicateRequest()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-idempotency",
            "idempotency@example.com",
            "Idempotency User"
        );

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);
        var idempotencyKey = Guid.NewGuid();

        // First booking
        await Seeder.SeedBookingAsync(user.Id, futureSlot, idempotencyKey);

var client = CreateAuthenticatedClient(
            "test-idempotency",
            "idempotency@example.com",
            "Idempotency User"
        );

        // Act - Retry same request
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = futureSlot,
            IdempotencyKey = idempotencyKey
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeTrue();

        // Verify only one booking in database
        var bookingCount = await Seeder.GetBookingCountAsync();
        bookingCount.Should().Be(1);
    }

    [Fact]
    public async Task Test_BookSlot_Validation_OneBookingPerDayEnforced()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-one-per-day",
            "oneperday@example.com",
            "One Per Day User"
        );

        var monday = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday);
        var slot1 = monday.AddHours(9); // 09:00
        var slot2 = monday.AddHours(10); // 10:00

        // Book first slot
        await Seeder.SeedBookingAsync(user.Id, slot1);

var client = CreateAuthenticatedClient(
            "test-one-per-day",
            "oneperday@example.com",
            "One Per Day User"
        );

        // Act - Attempt second slot on same day
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = slot2,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
        result.Message.Should().Contain("already have");
    }

    [Fact]
    public async Task Test_BookSlot_Validation_PastDateRejected()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-past-date",
            "pastdate@example.com",
            "Past Date User"
        );

var client = CreateAuthenticatedClient(
            "test-past-date",
            "pastdate@example.com",
            "Past Date User"
        );

        var pastSlot = DateTime.UtcNow.AddDays(-1);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = pastSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Test_BookSlot_Validation_BeyondMaxWeeks()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-beyond-max",
            "beyondmax@example.com",
            "Beyond Max User"
        );

var client = CreateAuthenticatedClient(
            "test-beyond-max",
            "beyondmax@example.com",
            "Beyond Max User"
        );

        // 13 weeks in future (exceeds 12-week limit)
        var farFutureSlot = DateTime.UtcNow.AddDays(13 * 7).AddHours(9);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = farFutureSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Test_BookSlot_Validation_OutsideWorkingHours()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-working-hours",
            "workinghours@example.com",
            "Working Hours User"
        );

var client = CreateAuthenticatedClient(
            "test-working-hours",
            "workinghours@example.com",
            "Working Hours User"
        );

        // Slot at 08:00 (before 09:00 start)
        var earlySlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(8);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = earlySlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Test_BookSlot_Validation_NonWorkingDay()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-working-days",
            "workingdays@example.com",
            "Working Days User"
        );

var client = CreateAuthenticatedClient(
            "test-working-days",
            "workingdays@example.com",
            "Working Days User"
        );

        // Slot on Saturday
        var saturdaySlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Saturday).AddHours(9);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = saturdaySlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Test_BookSlot_Validation_SlotNotAligned()
    {
        // Arrange
        var user = await Seeder.SeedUserAsync(
            "test-alignment",
            "alignment@example.com",
            "Alignment User"
        );

var client = CreateAuthenticatedClient(
            "test-alignment",
            "alignment@example.com",
            "Alignment User"
        );

        // Slot at 09:15 (not aligned to 30-min slots)
        var misalignedSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday)
            .AddHours(9).AddMinutes(15);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = misalignedSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var result = await response.Content.ReadFromJsonAsync<BookingResponse>();
        result!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Test_BookSlot_Unauthorized_NoAuthentication()
    {
        // Arrange
        var client = Factory.CreateClient();

        var futureSlot = GetNextWeekday(DateTime.UtcNow.AddDays(1), DayOfWeek.Monday).AddHours(9);

        // Act
        var response = await client.PostAsJsonAsync("/Calendar/Book", new
        {
            SlotDateTime = futureSlot,
            IdempotencyKey = Guid.NewGuid()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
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
}
