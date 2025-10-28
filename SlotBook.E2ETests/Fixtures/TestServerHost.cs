using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SlotBook.Models;

namespace SlotBook.E2ETests.Fixtures;

/// <summary>
/// Hosts the SlotBook application as a real Kestrel server for E2E tests.
/// </summary>
public class TestServerHost : IAsyncDisposable
{
    private IHost? _host;
    private readonly string _databaseName = $"E2ETestDb_{Guid.NewGuid()}";

    public string BaseUrl => "https://localhost:5001";

    public async Task StartAsync()
    {
        var builder = Host.CreateDefaultBuilder()
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseStartup<Program>();
                webBuilder.UseEnvironment("Testing");
                webBuilder.UseUrls(BaseUrl);

                webBuilder.ConfigureAppConfiguration((context, config) =>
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

                webBuilder.ConfigureServices(services =>
                {
                    // Remove SQLite and use in-memory database
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(_databaseName);
                    });
                });
            });

        _host = builder.Build();
        await _host.StartAsync();

        // Wait for server to be ready
        await Task.Delay(1000);
    }

    public async Task<ApplicationDbContext> GetDbContextAsync()
    {
        if (_host == null)
            throw new InvalidOperationException("Host not started");

        var scope = _host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
        return context;
    }

    public async ValueTask DisposeAsync()
    {
        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
    }
}
