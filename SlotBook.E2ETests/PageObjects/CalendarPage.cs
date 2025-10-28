using Microsoft.Playwright;

namespace SlotBook.E2ETests.PageObjects;

/// <summary>
/// Page Object for Calendar page interactions.
/// </summary>
public class CalendarPage : BasePage
{
    public CalendarPage(IPage page, string baseUrl) : base(page, baseUrl)
    {
    }

    /// <summary>
    /// Navigate to calendar page.
    /// </summary>
    public async Task NavigateAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/Calendar");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Get slot element by date/time.
    /// Assumes slots have data-slot-time attribute in ISO 8601 format.
    /// </summary>
    private string GetSlotSelector(DateTime slotDateTime)
    {
        return $"[data-slot-time='{slotDateTime:yyyy-MM-ddTHH:mm}']";
    }

    /// <summary>
    /// Check if slot is available (white/clickable).
    /// </summary>
    public async Task<bool> IsSlotAvailableAsync(DateTime slotDateTime)
    {
        await NavigateToWeekContainingAsync(slotDateTime);

        var selector = GetSlotSelector(slotDateTime);
        var element = await Page.QuerySelectorAsync(selector);

        if (element == null) return false;

        var classes = await element.GetAttributeAsync("class") ?? string.Empty;
        return classes.Contains("available") && !classes.Contains("booked") && !classes.Contains("taken");
    }

    /// <summary>
    /// Check if slot is booked by current user (green).
    /// </summary>
    public async Task<bool> IsSlotBookedByMeAsync(DateTime slotDateTime)
    {
        await NavigateToWeekContainingAsync(slotDateTime);

        var selector = GetSlotSelector(slotDateTime);
        var element = await Page.QuerySelectorAsync(selector);

        if (element == null) return false;

        var classes = await element.GetAttributeAsync("class") ?? string.Empty;
        return classes.Contains("my-booking") || classes.Contains("booked");
    }

    /// <summary>
    /// Check if slot is taken by another user (gray).
    /// </summary>
    public async Task<bool> IsSlotTakenByOtherAsync(DateTime slotDateTime)
    {
        await NavigateToWeekContainingAsync(slotDateTime);

        var selector = GetSlotSelector(slotDateTime);
        var element = await Page.QuerySelectorAsync(selector);

        if (element == null) return false;

        var classes = await element.GetAttributeAsync("class") ?? string.Empty;
        return classes.Contains("taken") || classes.Contains("unavailable");
    }

    /// <summary>
    /// Navigate to the week containing the specified date.
    /// </summary>
    private async Task NavigateToWeekContainingAsync(DateTime targetDate)
    {
        // Try to find the slot on current page first
        var selector = GetSlotSelector(targetDate);
        var element = await Page.QuerySelectorAsync(selector);

        if (element != null)
        {
            return; // Slot already visible
        }

        // Navigate forward week by week until we find the slot (max 12 weeks)
        for (int i = 0; i < 12; i++)
        {
            await NavigateNextWeekAsync();
            await Task.Delay(300); // Wait for navigation

            element = await Page.QuerySelectorAsync(selector);
            if (element != null)
            {
                return; // Found the slot
            }
        }

        throw new InvalidOperationException($"Could not navigate to week containing {targetDate:yyyy-MM-dd}. Slot not found after 12 weeks.");
    }

    /// <summary>
    /// Book an available slot by clicking on it.
    /// </summary>
    public async Task BookSlotAsync(DateTime slotDateTime)
    {
        // Navigate to the week containing this slot
        await NavigateToWeekContainingAsync(slotDateTime);

        var selector = GetSlotSelector(slotDateTime);

        // Wait for slot to be visible
        await Page.WaitForSelectorAsync(selector, new PageWaitForSelectorOptions { Timeout = 5000 });

        // Wait for and click the book button within the slot
        // Use both data-testid (initial render) and .book-btn class (after JS updates)
        var buttonSelector = $"{selector} [data-testid='book-slot-btn'], {selector} .book-btn";
        try
        {
            // First, check if JavaScript loaded
            var jsLoaded = await Page.EvaluateAsync<bool>("() => typeof CalendarModule !== 'undefined'");
            Console.WriteLine($"[BookSlotAsync] Calendar JavaScript loaded: {jsLoaded}");

            // Wait for the button to be visible (either testid or class)
            await Page.WaitForSelectorAsync(buttonSelector, new PageWaitForSelectorOptions { Timeout = 5000 });

            Console.WriteLine($"[BookSlotAsync] Found button for slot {slotDateTime:yyyy-MM-dd HH:mm}");

            // Click and wait for network response
            var responseTask = Page.WaitForResponseAsync(response =>
                response.Url.Contains("/Calendar/Book") && response.Request.Method == "POST",
                new PageWaitForResponseOptions { Timeout = 10000 });

            await Page.ClickAsync(buttonSelector);

            Console.WriteLine($"[BookSlotAsync] Clicked button, waiting for response");

            await responseTask;

            Console.WriteLine($"[BookSlotAsync] Got response, waiting for UI update");

            // Wait for UI update
            await Task.Delay(1500);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BookSlotAsync] Error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Cancel a booking by clicking on it.
    /// </summary>
    public async Task CancelBookingAsync(DateTime slotDateTime)
    {
        // Navigate to the week containing this slot
        await NavigateToWeekContainingAsync(slotDateTime);

        var selector = GetSlotSelector(slotDateTime);

        // Find and click the cancel button within the slot
        var buttonSelector = $"{selector} [data-testid='cancel-booking-btn']";
        var cancelButton = await Page.QuerySelectorAsync(buttonSelector);

        if (cancelButton != null)
        {
            // Wait for network response
            var responseTask = Page.WaitForResponseAsync(response =>
                response.Url.Contains("/Calendar/Cancel") && response.Request.Method == "POST",
                new PageWaitForResponseOptions { Timeout = 10000 });

            await Page.ClickAsync(buttonSelector);
            await responseTask;
        }
        else
        {
            // Fallback: click the slot cell itself if it has my-booking class
            var responseTask = Page.WaitForResponseAsync(response =>
                response.Url.Contains("/Calendar/Cancel") && response.Request.Method == "POST",
                new PageWaitForResponseOptions { Timeout = 10000 });

            await Page.ClickAsync($"{selector}.my-booking");
            await responseTask;
        }

        // If there's a confirmation modal, confirm it
        var confirmButton = await Page.QuerySelectorAsync("[data-testid='confirm-cancel']");
        if (confirmButton != null)
        {
            await confirmButton.ClickAsync();
        }

        // Wait for UI update
        await Task.Delay(1500);
    }

    /// <summary>
    /// Navigate to next week.
    /// </summary>
    public async Task NavigateNextWeekAsync()
    {
        await Page.ClickAsync("[data-testid='next-week']");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Navigate to previous week.
    /// </summary>
    public async Task NavigatePreviousWeekAsync()
    {
        await Page.ClickAsync("[data-testid='previous-week']");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Get displayed week range text (e.g., "Oct 28 - Nov 3, 2025").
    /// </summary>
    public async Task<string> GetWeekDisplayTextAsync()
    {
        var selector = "[data-testid='week-display']";
        return await GetTextContentAsync(selector);
    }

    /// <summary>
    /// Check if success message is displayed (via Bootstrap toast).
    /// </summary>
    public async Task<bool> HasSuccessMessageAsync()
    {
        // Wait for toast to appear and become visible (try multiple times)
        for (int i = 0; i < 10; i++)
        {
            await Task.Delay(200);

            var toast = await Page.QuerySelectorAsync("#toast");
            if (toast != null)
            {
                var classes = await toast.GetAttributeAsync("class") ?? string.Empty;
                if (classes.Contains("show") || classes.Contains("showing"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Get success message text.
    /// </summary>
    public async Task<string> GetSuccessMessageAsync()
    {
        var selector = "#toast-message";
        return await GetTextContentAsync(selector);
    }

    /// <summary>
    /// Check if error message is displayed (via Bootstrap toast).
    /// </summary>
    public async Task<bool> HasErrorMessageAsync()
    {
        // Wait for toast to appear and become visible (try multiple times)
        for (int i = 0; i < 10; i++)
        {
            await Task.Delay(200);

            var toast = await Page.QuerySelectorAsync("#toast");
            if (toast != null)
            {
                var classes = await toast.GetAttributeAsync("class") ?? string.Empty;
                if (classes.Contains("show") || classes.Contains("showing"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Get error message text.
    /// </summary>
    public async Task<string> GetErrorMessageAsync()
    {
        var selector = "#toast-message";
        return await GetTextContentAsync(selector);
    }

    /// <summary>
    /// Check if "Next Week" button is disabled (at 12-week limit).
    /// </summary>
    public async Task<bool> IsNextWeekDisabledAsync()
    {
        var button = await Page.QuerySelectorAsync("[data-testid='next-week']");
        if (button == null) return false;

        var disabled = await button.GetAttributeAsync("disabled");
        return disabled != null;
    }

    /// <summary>
    /// Get current page URL.
    /// </summary>
    public string GetCurrentUrl() => Page.Url;

    /// <summary>
    /// Get slot background color for visual verification.
    /// </summary>
    public async Task<string> GetSlotBackgroundColorAsync(DateTime slotDateTime)
    {
        var selector = GetSlotSelector(slotDateTime);
        var element = await Page.QuerySelectorAsync(selector);

        if (element == null) return string.Empty;

        var color = await element.EvaluateAsync<string>("el => window.getComputedStyle(el).backgroundColor");
        return color;
    }
}
