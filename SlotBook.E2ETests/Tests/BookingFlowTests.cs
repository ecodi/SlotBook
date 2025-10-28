using FluentAssertions;
using SlotBook.E2ETests.Fixtures;
using SlotBook.E2ETests.Helpers;
using SlotBook.E2ETests.PageObjects;

namespace SlotBook.E2ETests.Tests;

/// <summary>
/// E2E tests for booking workflow.
/// Tests US-008 (Book available slot), US-009 (Prevent multiple bookings per day),
/// US-012 (Immediate booking confirmation)
/// </summary>
[Collection(nameof(PlaywrightCollection))]
public class BookingFlowTests : E2ETestBase
{
    public BookingFlowTests(PlaywrightFixture playwrightFixture) : base(playwrightFixture)
    {
    }

    [Fact]
    public async Task User_CanBookAvailableSlot_AndSeesConfirmation()
    {
        // Arrange - Use unique email to avoid conflicts with other tests
        var uniqueEmail = $"book-test-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "Book Test User");

        var targetSlot = DateTimeHelpers.GetNextMondayAt(9, 0);

        // Act - Book the slot
        await calendarPage.BookSlotAsync(targetSlot);
        await Task.Delay(1000);  // Wait for AJAX to complete

        // Assert - Slot should now be booked
        var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
        isBooked.Should().BeTrue("the slot should be marked as my booking");

        // Should show success message
        var hasSuccess = await calendarPage.HasSuccessMessageAsync();
        hasSuccess.Should().BeTrue("a success message should be displayed");
    }

    [Fact]
    public async Task User_CannotBookTwoSlotsOnSameDay()
    {
        // Arrange - Use unique email to avoid conflicts with other tests
        var uniqueEmail = $"one-per-day-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "One Per Day User");

        var firstSlot = DateTimeHelpers.GetNextTuesdayAt(9, 0);
        var secondSlot = DateTimeHelpers.GetNextTuesdayAt(10, 0);

        // Act - Book first slot
        await calendarPage.BookSlotAsync(firstSlot);
        await Task.Delay(1000);

        // Try to book second slot on same day
        await calendarPage.BookSlotAsync(secondSlot);
        await Task.Delay(1000);

        // Assert - First slot should be booked
        var firstBooked = await calendarPage.IsSlotBookedByMeAsync(firstSlot);
        firstBooked.Should().BeTrue("first slot should be successfully booked");

        // Second slot should NOT be booked
        var secondBooked = await calendarPage.IsSlotBookedByMeAsync(secondSlot);
        secondBooked.Should().BeFalse("second slot on same day should not be bookable");

        // Should show error message
        var hasError = await calendarPage.HasErrorMessageAsync();
        if (hasError)
        {
            var errorMessage = await calendarPage.GetErrorMessageAsync();
            errorMessage.Should().Contain("already have a booking", "error should indicate one-per-day rule");
        }
    }

    [Fact]
    public async Task User_CanBookSlotOnDifferentDays()
    {
        // Arrange - Use unique email to avoid conflicts with other tests
        var uniqueEmail = $"multi-day-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "Multi Day User");

        var mondaySlot = DateTimeHelpers.GetNextMondayAt(9, 0);
        var tuesdaySlot = DateTimeHelpers.GetNextTuesdayAt(9, 0);

        // Act - Book slots on different days
        await calendarPage.BookSlotAsync(mondaySlot);
        await Task.Delay(1000);

        await calendarPage.BookSlotAsync(tuesdaySlot);
        await Task.Delay(1000);

        // Assert - Both slots should be booked
        var mondayBooked = await calendarPage.IsSlotBookedByMeAsync(mondaySlot);
        var tuesdayBooked = await calendarPage.IsSlotBookedByMeAsync(tuesdaySlot);

        mondayBooked.Should().BeTrue("Monday slot should be booked");
        tuesdayBooked.Should().BeTrue("Tuesday slot should be booked");
    }

    [Fact]
    public async Task SlotColors_DisplayCorrectly_BasedOnStatus()
    {
        // Arrange - Use unique email to avoid conflicts with other tests
        var uniqueEmail = $"color-test-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "Color Test");

        var mySlot = DateTimeHelpers.GetNextMondayAt(9, 0);

        // Act - Book a slot
        await calendarPage.BookSlotAsync(mySlot);
        await Task.Delay(1000);

        // Assert - My booking should have "my-booking" class
        var isMyBooking = await calendarPage.IsSlotBookedByMeAsync(mySlot);
        isMyBooking.Should().BeTrue();

        // Available slot should have "available" class (check a different day)
        var availableSlot = DateTimeHelpers.GetNextTuesdayAt(9, 0);
        var isAvailable = await calendarPage.IsSlotAvailableAsync(availableSlot);
        isAvailable.Should().BeTrue("slot on different day should be available");
    }
}
