using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SlotBook.Models;
using System.Security.Claims;

namespace SlotBook.Controllers;

public class AuthController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuthController> _logger;
    private readonly IWebHostEnvironment _environment;

    public AuthController(ApplicationDbContext context, ILogger<AuthController> logger, IWebHostEnvironment environment)
    {
        _context = context;
        _logger = logger;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null, bool sessionExpired = false)
    {
        // In Testing environment, redirect to test-login
        if (_environment.IsEnvironment("Testing"))
        {
            return Redirect("/test-login?email=testuser@example.com&name=Test+User");
        }

        if (sessionExpired)
        {
            ViewBag.SessionExpired = true;
            ViewBag.Message = "Your session has expired. Please log in again to continue.";
        }

        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(GoogleResponse), new { returnUrl })
        };
        return Challenge(properties, "Google");
    }

    [HttpGet]
    public async Task<IActionResult> GoogleResponse(string? returnUrl = null)
    {
        var authenticateResult = await HttpContext.AuthenticateAsync("Cookies");

        if (!authenticateResult.Succeeded)
        {
            _logger.LogWarning("Google authentication failed");
            TempData["ErrorMessage"] = "Unable to log in with Google. Please try again later. If the problem persists, Google OAuth service may be temporarily unavailable.";
            return RedirectToAction("Index", "Home");
        }

        var claims = authenticateResult.Principal?.Claims;
        var googleId = claims?.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        var email = claims?.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
        var name = claims?.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;

        if (string.IsNullOrEmpty(googleId) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(name))
        {
            _logger.LogWarning("Missing required claims from Google authentication");
            TempData["ErrorMessage"] = "Unable to retrieve your Google account information. Please try logging in again.";
            return RedirectToAction("Index", "Home");
        }

        // Get or create user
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
            _logger.LogInformation("Created new user: {Email}", email);
        }
        else
        {
            // Update LastLoginAt for existing users
            user.LastLoginAt = DateTime.UtcNow;
            _context.Users.Update(user);
            _logger.LogInformation("User {Email} logged in", email);
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving user data during authentication");
            TempData["ErrorMessage"] = "An error occurred while creating your account. Please try again.";
            return RedirectToAction("Index", "Home");
        }

        return Redirect(returnUrl ?? "/Calendar");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Cookies");
        return RedirectToAction("Index", "Home");
    }
}
