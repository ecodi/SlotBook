using FluentAssertions;
using SlotBook.E2ETests.Fixtures;
using SlotBook.E2ETests.PageObjects;

namespace SlotBook.E2ETests.Tests;

/// <summary>
/// E2E tests for authentication and login flow.
/// Tests US-001 (First-time user Google login) and US-002 (Returning user automatic authentication)
/// </summary>
[Collection(nameof(PlaywrightCollection))]
public class LoginFlowTests : E2ETestBase
{
    public LoginFlowTests(PlaywrightFixture playwrightFixture) : base(playwrightFixture)
    {
    }

    [Fact]
    public async Task User_CanLoginWithTestEndpoint_AndSeesCalendar()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);

        // Act - Login using test endpoint
        var calendarPage = await loginHelper.LoginAsUserAsync(
            "testuser@example.com",
            "Test User"
        );

        // Assert - Should be redirected to calendar page (already done by LoginAsUserAsync)
        Page.Url.Should().Contain("/Calendar");

        // Verify calendar page elements are visible
        var weekDisplay = await calendarPage.GetWeekDisplayTextAsync();
        weekDisplay.Should().NotBeEmpty();

        // Verify calendar view container is present
        var hasCalendarView = await Page.QuerySelectorAsync("[data-testid='calendar-view']") != null;
        hasCalendarView.Should().BeTrue();
    }

    [Fact]
    public async Task User_CanLogout_AndIsRedirectedToLogin()
    {
        // Arrange
        var loginHelper = new LoginHelper(Page, BaseUrl);
        await loginHelper.LoginAsUserAsync("logout-test@example.com", "Logout Test");

        // Verify logged in
        var isLoggedIn = await loginHelper.IsLoggedInAsync();
        isLoggedIn.Should().BeTrue();

        // Act - Logout
        await loginHelper.LogoutAsync();

        // Assert - Should be redirected to login page
        Page.Url.Should().Contain("/Account/Login");

        // Verify not logged in anymore
        isLoggedIn = await loginHelper.IsLoggedInAsync();
        isLoggedIn.Should().BeFalse();
    }

    [Fact]
    public async Task MultipleUsers_CanLoginSimultaneously_WithSeparateSessions()
    {
        // Arrange - Create two separate browser contexts (two users)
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

            // Act - Both users log in
            await loginHelper1.LoginAsUserAsync("user1@example.com", "User One");
            await loginHelper2.LoginAsUserAsync("user2@example.com", "User Two");

            // Assert - Both should be on calendar page
            page1.Url.Should().Contain("/Calendar");
            page2.Url.Should().Contain("/Calendar");

            // Both should see calendar view
            var hasCalendar1 = await page1.QuerySelectorAsync("[data-testid='calendar-view']") != null;
            var hasCalendar2 = await page2.QuerySelectorAsync("[data-testid='calendar-view']") != null;

            hasCalendar1.Should().BeTrue();
            hasCalendar2.Should().BeTrue();
        }
        finally
        {
            await page1.CloseAsync();
            await page2.CloseAsync();
            await context1.CloseAsync();
            await context2.CloseAsync();
        }
    }
}
