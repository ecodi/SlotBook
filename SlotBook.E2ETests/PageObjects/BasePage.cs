using Microsoft.Playwright;

namespace SlotBook.E2ETests.PageObjects;

/// <summary>
/// Base class for all Page Objects, providing common functionality.
/// </summary>
public abstract class BasePage
{
    protected readonly IPage Page;
    protected readonly string BaseUrl;

    protected BasePage(IPage page, string baseUrl)
    {
        Page = page;
        BaseUrl = baseUrl;
    }

    /// <summary>
    /// Wait for element matching selector.
    /// </summary>
    protected async Task<IElementHandle> WaitForSelectorAsync(string selector, int timeoutMs = 5000)
    {
        var element = await Page.WaitForSelectorAsync(selector, new PageWaitForSelectorOptions
        {
            Timeout = timeoutMs
        });

        return element ?? throw new InvalidOperationException($"Element with selector '{selector}' not found");
    }

    /// <summary>
    /// Check if element exists (without waiting).
    /// </summary>
    protected async Task<bool> ElementExistsAsync(string selector)
    {
        return await Page.QuerySelectorAsync(selector) != null;
    }

    /// <summary>
    /// Get text content of element.
    /// </summary>
    protected async Task<string> GetTextContentAsync(string selector)
    {
        return await Page.TextContentAsync(selector) ?? string.Empty;
    }

    /// <summary>
    /// Click element and wait for URL change.
    /// </summary>
    protected async Task ClickAndNavigateAsync(string selector)
    {
        await Page.ClickAsync(selector);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Wait for URL to match pattern.
    /// </summary>
    public async Task WaitForUrlAsync(string urlPattern, int timeoutMs = 5000)
    {
        await Page.WaitForURLAsync(urlPattern, new PageWaitForURLOptions
        {
            Timeout = timeoutMs
        });
    }
}
