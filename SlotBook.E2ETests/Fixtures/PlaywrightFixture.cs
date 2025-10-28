using Microsoft.Playwright;

namespace SlotBook.E2ETests.Fixtures;

/// <summary>
/// Fixture for managing Playwright browser and test server lifecycle across test classes.
/// Implements IAsyncLifetime for proper async setup/teardown with xUnit.
/// </summary>
public class PlaywrightFixture : IAsyncLifetime
{
    public IPlaywright? Playwright { get; private set; }
    public IBrowser? Browser { get; private set; }
    public TestServerProcess? Server { get; private set; }

    /// <summary>
    /// Initialize test server, Playwright, and launch browser once for all tests in the collection.
    /// </summary>
    public async Task InitializeAsync()
    {
        Console.WriteLine("[PlaywrightFixture] Starting test server...");

        // Start the SlotBook application as a background process
        Server = new TestServerProcess();
        await Server.StartAsync();

        Console.WriteLine($"[PlaywrightFixture] Server started at {Server.BaseUrl}");
        Console.WriteLine("[PlaywrightFixture] Initializing Playwright...");

        // Install Playwright browsers if not already installed
        // Run: .\bin\Debug\net9.0\playwright.ps1 install

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,        // Set to false for debugging
            SlowMo = 0,             // Slow down by N milliseconds (useful for debugging)
            Timeout = 30000,        // Launch timeout
            Args = new[]
            {
                "--ignore-certificate-errors",  // For localhost SSL certificates
                "--disable-gpu",
                "--no-sandbox"
            }
        });

        Console.WriteLine("[PlaywrightFixture] Browser launched successfully");
    }

    /// <summary>
    /// Cleanup browser, Playwright, and server resources.
    /// </summary>
    public async Task DisposeAsync()
    {
        Console.WriteLine("[PlaywrightFixture] Cleaning up resources...");

        if (Browser != null)
        {
            await Browser.CloseAsync();
            await Browser.DisposeAsync();
        }

        Playwright?.Dispose();

        if (Server != null)
        {
            await Server.DisposeAsync();
        }

        Console.WriteLine("[PlaywrightFixture] Cleanup complete");
    }
}

/// <summary>
/// xUnit collection definition for sharing PlaywrightFixture across test classes.
/// </summary>
[CollectionDefinition(nameof(PlaywrightCollection))]
public class PlaywrightCollection : ICollectionFixture<PlaywrightFixture>
{
    // This class is never instantiated. It's just a marker for xUnit.
}
