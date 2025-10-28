using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SlotBook.Models;

namespace SlotBook.Controllers;

/// <summary>
/// Test-only authentication controller for E2E tests.
/// Only enabled when ASPNETCORE_ENVIRONMENT = "Testing"
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class TestAuthController : Controller
{
    private readonly IWebHostEnvironment _environment;
    private readonly ApplicationDbContext _context;

    public TestAuthController(IWebHostEnvironment environment, ApplicationDbContext context)
    {
        _environment = environment;
        _context = context;
    }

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
        if (!_environment.IsEnvironment("Testing"))
        {
            return NotFound("Test login is only available in Testing environment");
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Email and name are required");
        }

        // Generate or retrieve consistent GoogleId for this test user
        var googleId = $"google-test-{email.GetHashCode():X}"; // Stable ID per email

        // Get or create user in database (same as AuthController.GoogleResponse)
        var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
        if (user == null)
        {
            user = new User
            {
                GoogleId = googleId,
                Email = email,
                Name = name,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
        }
        else
        {
            user.LastLoginAt = DateTime.UtcNow;
            _context.Users.Update(user);
        }

        await _context.SaveChangesAsync();

        // Create claims matching Google OAuth pattern
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, googleId),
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
        if (!_environment.IsEnvironment("Testing"))
        {
            return NotFound("Test logout is only available in Testing environment");
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/Account/Login");
    }

    /// <summary>
    /// Clear all test data from in-memory database
    /// </summary>
    [HttpPost("/test-reset-database")]
    public async Task<IActionResult> ResetDatabase()
    {
        if (!_environment.IsEnvironment("Testing"))
        {
            return NotFound("Database reset is only available in Testing environment");
        }

        // Clear all bookings and users
        _context.Bookings.RemoveRange(_context.Bookings);
        _context.Users.RemoveRange(_context.Users);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Database cleared successfully" });
    }
}
