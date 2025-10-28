using Microsoft.Playwright;

namespace SlotBook.E2ETests.PageObjects;

/// <summary>
/// Helper for authentication in E2E tests using test login endpoint.
/// </summary>
public class LoginHelper : BasePage
{
    public LoginHelper(IPage page, string baseUrl) : base(page, baseUrl)
    {
    }

    /// <summary>
    /// Navigate to login page.
    /// </summary>
    public async Task NavigateToLoginPageAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
    }

    /// <summary>
    /// Login as specified user using test endpoint.
    /// This creates a real authenticated session via TestAuthController.
    /// </summary>
    /// <param name="email">User email</param>
    /// <param name="name">User display name</param>
    /// <returns>CalendarPage for fluent API</returns>
    public async Task<CalendarPage> LoginAsUserAsync(string email, string name)
    {
        // Navigate to test login endpoint (only works in Testing environment)
        // This will automatically redirect to Calendar page after authentication
        await Page.GotoAsync($"{BaseUrl}/test-login?email={Uri.EscapeDataString(email)}&name={Uri.EscapeDataString(name)}",
            new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

        // GotoAsync already waits for navigation, no need to wait again

        return new CalendarPage(Page, BaseUrl);
    }

    /// <summary>
    /// Check if user is logged in by looking for Calendar page elements.
    /// </summary>
    public async Task<bool> IsLoggedInAsync()
    {
        await Page.GotoAsync(BaseUrl);

        // If redirected to login page, not logged in
        if (Page.Url.Contains("/Account/Login"))
        {
            return false;
        }

        // If we can see calendar elements, logged in
        return await ElementExistsAsync("[data-testid='calendar-view']");
    }

    /// <summary>
    /// Logout using test endpoint.
    /// </summary>
    public async Task LogoutAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/test-logout");
        await WaitForUrlAsync($"{BaseUrl}/Account/Login");
    }
}
