using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SlotBook.Models;

namespace SlotBook.E2ETests.Fixtures;

/// <summary>
/// Custom Web Application Factory for E2E tests with real browser interaction.
/// Configures the app to use in-memory database and test authentication.
/// </summary>
public class E2EWebApplicationFactory : WebApplicationFactory<Program>
{
    private IHost? _host;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Set Testing environment (enables TestAuthController and in-memory DB)
        builder.UseEnvironment("Testing");

        // Add test configuration
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                // Google OAuth credentials (not used in Testing environment, but may be validated)
                { "Authentication:Google:ClientId", "test-client-id" },
                { "Authentication:Google:ClientSecret", "test-client-secret" },

                // Booking settings
                { "BookingSettings:SlotLengthMinutes", "30" },
                { "BookingSettings:WorkingHours:StartTime", "09:00" },
                { "BookingSettings:WorkingHours:EndTime", "17:00" },
                { "BookingSettings:WorkingDays:0", "Monday" },
                { "BookingSettings:WorkingDays:1", "Tuesday" },
                { "BookingSettings:WorkingDays:2", "Wednesday" },
                { "BookingSettings:WorkingDays:3", "Thursday" },
                { "BookingSettings:WorkingDays:4", "Friday" },
                { "BookingSettings:TimeDisplayFormat", "24-hour" },
                { "BookingSettings:MaxWeeksInFuture", "12" }
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Create a real host with Kestrel
        var testHost = builder.Build();
        builder.ConfigureWebHost(webHostBuilder =>
        {
            webHostBuilder.UseKestrel();
            webHostBuilder.UseUrls("http://localhost:5001"); // Use HTTP for testing (cert issues)
        });

        _host = builder.Build();
        _host.Start();

        return testHost;
    }

    /// <summary>
    /// Creates and seeds a test database with initial data.
    /// </summary>
    public async Task<ApplicationDbContext> CreateDbContextAsync()
    {
        var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    /// <summary>
    /// Gets the base URL for E2E tests.
    /// </summary>
    public string GetBaseUrl()
    {
        return "http://localhost:5001"; // Use HTTP for testing
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _host?.Dispose();
    }
}
