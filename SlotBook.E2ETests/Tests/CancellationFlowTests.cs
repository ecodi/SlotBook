using FluentAssertions;
using SlotBook.E2ETests.Fixtures;
using SlotBook.E2ETests.Helpers;
using SlotBook.E2ETests.PageObjects;

namespace SlotBook.E2ETests.Tests;

/// <summary>
/// E2E tests for booking cancellation workflow.
/// Tests US-016 (Cancel own booking), US-018 (Immediate slot availability after cancellation)
/// </summary>
[Collection(nameof(PlaywrightCollection))]
public class CancellationFlowTests : E2ETestBase
{
    public CancellationFlowTests(PlaywrightFixture playwrightFixture) : base(playwrightFixture)
    {
    }

    [Fact]
    public async Task User_CanCancelOwnBooking_AndSlotBecomesAvailable()
    {
        // Arrange - Login and book a slot (use unique email)
        var uniqueEmail = $"cancel-test-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "Cancel Test");

        var targetSlot = DateTimeHelpers.GetNextMondayAt(9, 0);

        await calendarPage.BookSlotAsync(targetSlot);
        await Task.Delay(1000);

        // Verify booking exists
        var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
        isBooked.Should().BeTrue("slot should be initially booked");

        // Act - Cancel the booking
        await calendarPage.CancelBookingAsync(targetSlot);
        await Task.Delay(1000);

        // Assert - Slot should now be available
        var isAvailableAfterCancel = await calendarPage.IsSlotAvailableAsync(targetSlot);
        isAvailableAfterCancel.Should().BeTrue("slot should be available after cancellation");

        // Should no longer be my booking
        var stillBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
        stillBooked.Should().BeFalse("slot should not be marked as my booking after cancellation");
    }

    [Fact]
    public async Task CanceledSlot_BecomesImmediatelyAvailable_ToOtherUsers()
    {
        // Arrange - User 1 books a slot
        var context1 = await PlaywrightFixture.Browser!.NewContextAsync(new Microsoft.Playwright.BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });
        var context2 = await PlaywrightFixture.Browser!.NewContextAsync(new Microsoft.Playwright.BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        });

        var page1 = await context1.NewPageAsync();
        var page2 = await context2.NewPageAsync();

        try
        {
            var loginHelper1 = new LoginHelper(page1, BaseUrl);
            var loginHelper2 = new LoginHelper(page2, BaseUrl);

            var uniqueEmail1 = $"user1-cancel-{Guid.NewGuid():N}@example.com";
            var uniqueEmail2 = $"user2-cancel-{Guid.NewGuid():N}@example.com";

            var calendar1 = await loginHelper1.LoginAsUserAsync(uniqueEmail1, "User One Cancel");
            var calendar2 = await loginHelper2.LoginAsUserAsync(uniqueEmail2, "User Two Cancel");

            var targetSlot = DateTimeHelpers.GetNextWednesdayAt(9, 0);

            // User 1 books the slot
            await calendar1.BookSlotAsync(targetSlot);
            await Task.Delay(1000);

            // User 2 should see slot as taken
            await page2.ReloadAsync();
            await Task.Delay(1000);
            var isTakenByOther = await calendar2.IsSlotTakenByOtherAsync(targetSlot);
            isTakenByOther.Should().BeTrue("User 2 should see slot as taken by User 1");

            // Act - User 1 cancels
            await calendar1.CancelBookingAsync(targetSlot);
            await Task.Delay(1000);

            // Assert - User 2 should now see slot as available
            await page2.ReloadAsync();
            await Task.Delay(1000);
            var isAvailable = await calendar2.IsSlotAvailableAsync(targetSlot);
            isAvailable.Should().BeTrue("User 2 should see slot as available after User 1 canceled");
        }
        finally
        {
            await page1.CloseAsync();
            await page2.CloseAsync();
            await context1.CloseAsync();
            await context2.CloseAsync();
        }
    }

    [Fact]
    public async Task User_CanRebookSlot_AfterCanceling()
    {
        // Arrange - Use unique email
        var uniqueEmail = $"rebook-test-{Guid.NewGuid():N}@example.com";
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync(uniqueEmail, "Rebook Test");

        var targetSlot = DateTimeHelpers.GetNextMondayAt(10, 0);

        // Book
        await calendarPage.BookSlotAsync(targetSlot);
        await Task.Delay(1000);

        // Cancel
        await calendarPage.CancelBookingAsync(targetSlot);
        await Task.Delay(1000);

        // Act - Rebook the same slot
        await calendarPage.BookSlotAsync(targetSlot);
        await Task.Delay(1000);

        // Assert - Should be booked again
        var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
        isBooked.Should().BeTrue("user should be able to rebook the same slot");
    }
}
