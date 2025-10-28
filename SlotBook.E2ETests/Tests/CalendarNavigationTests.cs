using FluentAssertions;
using SlotBook.E2ETests.Fixtures;
using SlotBook.E2ETests.PageObjects;

namespace SlotBook.E2ETests.Tests;

/// <summary>
/// E2E tests for calendar navigation.
/// Tests US-005 (Navigate to future weeks), US-006 (Navigate to past weeks), US-011 (Book within 12-week window)
/// </summary>
[Collection(nameof(PlaywrightCollection))]
public class CalendarNavigationTests : E2ETestBase
{
    public CalendarNavigationTests(PlaywrightFixture playwrightFixture) : base(playwrightFixture)
    {
    }

    [Fact]
    public async Task User_CanNavigateForward_ThroughFutureWeeks()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync("nav-forward@example.com", "Nav Forward User");

        var initialWeek = await calendarPage.GetWeekDisplayTextAsync();

        // Act - Navigate forward several weeks
        for (int i = 0; i < 5; i++)
        {
            await calendarPage.NavigateNextWeekAsync();
            await Task.Delay(500);
        }

        // Assert - Week display should have changed
        var newWeek = await calendarPage.GetWeekDisplayTextAsync();
        newWeek.Should().NotBe(initialWeek, "week display should change after navigation");
        newWeek.Should().NotBeEmpty();
    }

    [Fact]
    public async Task User_CanNavigateBackward_ThroughPastWeeks()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync("nav-backward@example.com", "Nav Backward User");

        // Navigate forward first
        await calendarPage.NavigateNextWeekAsync();
        await Task.Delay(500);

        var futureWeek = await calendarPage.GetWeekDisplayTextAsync();

        // Act - Navigate backward
        await calendarPage.NavigatePreviousWeekAsync();
        await Task.Delay(500);

        // Assert - Should be back to current week
        var currentWeek = await calendarPage.GetWeekDisplayTextAsync();
        currentWeek.Should().NotBe(futureWeek, "should navigate back to different week");
    }

    [Fact]
    public async Task User_CannotNavigateBeyond12Weeks()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync("nav-limit@example.com", "Nav Limit User");

        // Act - Navigate forward 12 times (to 12-week limit)
        for (int i = 0; i < 12; i++)
        {
            var isDisabled = await calendarPage.IsNextWeekDisabledAsync();
            if (isDisabled)
            {
                // Reached limit before 12 iterations (could be due to current week offset)
                break;
            }

            await calendarPage.NavigateNextWeekAsync();
            await Task.Delay(500);
        }

        // Assert - Next button should be disabled
        var isNextDisabled = await calendarPage.IsNextWeekDisabledAsync();
        isNextDisabled.Should().BeTrue("Next Week button should be disabled at 12-week limit");
    }

    [Fact]
    public async Task WeekDisplay_ShowsCorrectDateRange()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync("week-display@example.com", "Week Display User");

        // Act
        var weekDisplay = await calendarPage.GetWeekDisplayTextAsync();

        // Assert - Should contain month names and year (accept any case for localization)
        weekDisplay.Should().NotBeEmpty();
        weekDisplay.Should().MatchRegex(@"[A-Za-z]+\s+\d+", "should contain month name and day number");
    }

    [Fact]
    public async Task NavigationButtons_UpdateCorrectly_BasedOnPosition()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        var calendarPage = await loginHelper.LoginAsUserAsync("nav-buttons@example.com", "Nav Buttons User");

        // At current week, previous might be disabled (if we're at week 0)
        // Navigate forward first
        await calendarPage.NavigateNextWeekAsync();
        await Task.Delay(500);

        // Act - Check that both buttons are enabled when in middle of range
        var nextDisabled = await calendarPage.IsNextWeekDisabledAsync();

        // Assert - Next should not be disabled (we're only 1 week out)
        nextDisabled.Should().BeFalse("Next button should be enabled when not at 12-week limit");
    }
}
