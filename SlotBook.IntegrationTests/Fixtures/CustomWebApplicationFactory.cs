using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SlotBook.IntegrationTests.Helpers;
using SlotBook.Models;

namespace SlotBook.IntegrationTests.Fixtures;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"TestDb_{Guid.NewGuid()}";
    
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Add test configuration with dummy Google OAuth credentials
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Authentication:Google:ClientId", "test-client-id" },
                { "Authentication:Google:ClientSecret", "test-client-secret" },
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

        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IDbContextOptionsConfiguration<ApplicationDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add in-memory database for testing (use consistent name per factory instance)
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
            });

            // Add test authentication (Google OAuth is skipped in Testing environment via Program.cs)
            services.AddAuthentication(options =>
                {
                    options.DefaultScheme = AuthenticationHelper.TestAuthScheme;
                    options.DefaultAuthenticateScheme = AuthenticationHelper.TestAuthScheme;
                    options.DefaultChallengeScheme = AuthenticationHelper.TestAuthScheme;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(AuthenticationHelper.TestAuthScheme, options => { });
        });

        // Ensure database is created after host is built
        builder.UseEnvironment("Testing");
    }

    public override ValueTask DisposeAsync()
    {
        // Dispose the factory properly
        return base.DisposeAsync();
    }
}
