using Microsoft.Playwright;

namespace SlotBook.E2ETests.Fixtures;

/// <summary>
/// Base class for E2E tests providing browser context and page management.
/// </summary>
[Collection(nameof(PlaywrightCollection))]
public abstract class E2ETestBase : IAsyncLifetime
{
    protected readonly PlaywrightFixture PlaywrightFixture;
    protected IBrowserContext Context { get; private set; } = null!;
    protected IPage Page { get; private set; } = null!;
    protected string BaseUrl => PlaywrightFixture.Server?.BaseUrl ?? throw new InvalidOperationException("Server not started");

    protected E2ETestBase(PlaywrightFixture playwrightFixture)
    {
        PlaywrightFixture = playwrightFixture;
    }

    /// <summary>
    /// Setup executed before each test: create browser context and page.
    /// Server is already running from PlaywrightFixture.
    /// </summary>
    public virtual async Task InitializeAsync()
    {
        if (PlaywrightFixture.Browser == null)
        {
            throw new InvalidOperationException("Browser is not initialized");
        }

        if (PlaywrightFixture.Server == null)
        {
            throw new InvalidOperationException("Server is not started");
        }

        // Clear database before each test to ensure isolation
        await ClearDatabaseAsync();

        // Create new browser context (isolated cookies, storage, etc.)
        Context = await PlaywrightFixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1920, Height = 1080 },

            // Optional: Record video for debugging failures
            RecordVideoDir = "videos/",
            RecordVideoSize = new RecordVideoSize { Width = 1280, Height = 720 },

            // Optional: Capture screenshots on failure (configured per test)
            // ScreenshotOptions can be set when calling Page.ScreenshotAsync()
        });

        // Create new page
        Page = await Context.NewPageAsync();

        // Optional: Enable console logging from browser for debugging
        Page.Console += (_, msg) => Console.WriteLine($"[Browser Console] {msg.Text}");

        // Optional: Log page errors
        Page.PageError += (_, error) => Console.WriteLine($"[Page Error] {error}");
    }

    /// <summary>
    /// Clear the in-memory database before each test for isolation.
    /// </summary>
    private async Task ClearDatabaseAsync()
    {
        try
        {
            using var httpClient = new HttpClient();
            var response = await httpClient.PostAsync($"{BaseUrl}/test-reset-database", null);
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"[E2ETestBase] Warning: Failed to clear database - {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[E2ETestBase] Warning: Exception clearing database - {ex.Message}");
        }
    }

    /// <summary>
    /// Cleanup executed after each test: close page and context.
    /// Server is disposed by PlaywrightFixture at the end of all tests.
    /// </summary>
    public virtual async Task DisposeAsync()
    {
        // Take screenshot on test failure (optional, requires test result detection)
        // This can be implemented with a more sophisticated approach using ITestOutputHelper

        if (Page != null)
        {
            await Page.CloseAsync();
        }

        if (Context != null)
        {
            await Context.CloseAsync();
        }
    }

    /// <summary>
    /// Helper: Take screenshot for debugging.
    /// </summary>
    protected async Task TakeScreenshotAsync(string filename)
    {
        await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = $"screenshots/{filename}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.png",
            FullPage = true
        });
    }

    /// <summary>
    /// Helper: Wait for network to be idle (useful after navigation or AJAX calls).
    /// </summary>
    protected async Task WaitForNetworkIdleAsync(int timeoutMs = 5000)
    {
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions
        {
            Timeout = timeoutMs
        });
    }
}
