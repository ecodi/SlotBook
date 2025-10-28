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
