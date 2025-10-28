using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace SlotBook.E2ETests.Infrastructure;

/// <summary>
/// Test-only authentication controller for E2E tests.
/// Only enabled when ASPNETCORE_ENVIRONMENT = "Testing"
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class TestAuthController : Controller
{
    /// <summary>
    /// Test login endpoint that creates authenticated session without real Google OAuth.
    /// </summary>
    /// <param name="email">User email (required)</param>
    /// <param name="name">User display name (required)</param>
    /// <returns>Redirect to Calendar page with authenticated session</returns>
    [HttpGet("/test-login")]
    public async Task<IActionResult> TestLogin(string email, string name)
    {
        // Security: only allow in Testing environment
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (environment != "Testing")
        {
            return NotFound("Test login is only available in Testing environment");
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Email and name are required");
        }

        // Create claims matching Google OAuth pattern
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, $"google-test-{Guid.NewGuid()}"),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, name)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        // Sign in user (creates authentication cookie)
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
            });

        return Redirect("/Calendar");
    }

    /// <summary>
    /// Test logout endpoint
    /// </summary>
    [HttpGet("/test-logout")]
    public async Task<IActionResult> TestLogout()
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (environment != "Testing")
        {
            return NotFound("Test logout is only available in Testing environment");
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/Account/Login");
    }
}
