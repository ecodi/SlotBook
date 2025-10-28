# E2E Test Examples

Quick examples showing how to run and debug E2E tests.

## Running Tests

### Run all E2E tests
```bash
dotnet test SlotBook.E2ETests/
```

### Run specific test class
```bash
# All booking tests
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~BookingFlowTests"

# All concurrency tests
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~ConcurrencyTests"
```

### Run single test
```bash
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~User_CanBookAvailableSlot_AndSeesConfirmation"
```

### Run with verbose output
```bash
dotnet test SlotBook.E2ETests/ --logger "console;verbosity=detailed"
```

## Debugging Scenarios

### 1. Watch a Test in Action

**Goal**: See the browser perform test actions.

**Steps:**

1. Edit `Fixtures/PlaywrightFixture.cs`:
   ```csharp
   Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
   {
       Headless = false,  // Changed from true
       SlowMo = 1000      // 1 second delay between actions
   });
   ```

2. Run a test:
   ```bash
   dotnet test SlotBook.E2ETests/ --filter "User_CanBookAvailableSlot_AndSeesConfirmation"
   ```

3. Watch Chrome open and execute the test!

4. **Don't forget to revert** `Headless` back to `true` when done.

---

### 2. Debug Concurrency Test

**Goal**: Understand how two users interact.

**Steps:**

1. Set `Headless = false` and `SlowMo = 2000`

2. Run the concurrency test:
   ```bash
   dotnet test SlotBook.E2ETests/ --filter "TwoUsers_BookingSameSlot_OnlyOneSucceeds"
   ```

3. You'll see **two browser windows** opening (one per user) and both trying to book the same slot.

4. Observe:
   - Both start with slot available (white)
   - Both click "Book" nearly simultaneously
   - One turns green (success)
   - Other stays white or shows error message

---

### 3. Take Screenshots During Test

**Goal**: Capture page state at specific points.

**Example:**

```csharp
[Fact]
public async Task Debug_BookingFlow()
{
    var loginHelper = new LoginHelper(Page, BaseUrl);
    var calendarPage = await loginHelper.LoginAsUserAsync("debug@example.com", "Debug User");

    await TakeScreenshotAsync("01-after-login");

    var targetSlot = DateTimeHelpers.GetNextMondayAt(9, 0);

    await TakeScreenshotAsync("02-before-booking");

    await calendarPage.BookSlotAsync(targetSlot);
    await Task.Delay(1000);

    await TakeScreenshotAsync("03-after-booking");

    // Find screenshots in SlotBook.E2ETests/screenshots/
}
```

---

### 4. Debug Failing Test

**Scenario**: Test fails in CI but passes locally.

**Steps:**

1. **Download video from GitHub Actions**:
   - Go to failed workflow run
   - Download "playwright-videos" artifact
   - Watch the video to see what happened

2. **Reproduce locally with same settings**:
   ```csharp
   Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
   {
       Headless = true,  // Same as CI
       SlowMo = 0        // Same as CI
   });
   ```

3. **Add explicit waits** if timing issues:
   ```csharp
   await calendarPage.BookSlotAsync(targetSlot);
   await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);  // Wait for AJAX
   await Task.Delay(1000);  // Extra safety margin
   ```

---

### 5. Interactive Debugging with Playwright Inspector

**Goal**: Step through test actions one by one.

**Steps:**

1. **Windows PowerShell:**
   ```powershell
   $env:PWDEBUG=1
   dotnet test SlotBook.E2ETests/ --filter "User_CanBookAvailableSlot_AndSeesConfirmation"
   ```

2. **Linux/macOS:**
   ```bash
   PWDEBUG=1 dotnet test SlotBook.E2ETests/ --filter "User_CanBookAvailableSlot_AndSeesConfirmation"
   ```

3. **Playwright Inspector opens**:
   - Step through actions with ▶️ button
   - Inspect element locators
   - View action log
   - Modify selectors on the fly

---

### 6. Test Multi-User Scenario Locally

**Goal**: Verify two users can't double-book.

**Test to Run:**
```bash
dotnet test SlotBook.E2ETests/ --filter "TwoUsers_BookingSameSlot_OnlyOneSucceeds"
```

**What happens:**
- Two browser contexts created (two separate users)
- Both see slot as available
- Both click "Book" simultaneously
- Only one gets the booking (optimistic locking works!)
- Other sees error message

**Set `SlowMo = 3000`** to see it clearly.

---

## Writing New Tests

### Example: Test Booking in Week 5

```csharp
[Fact]
public async Task User_CanBookSlot_InWeek5()
{
    // Arrange
    var loginHelper = new LoginHelper(Page, BaseUrl);
    var calendarPage = await loginHelper.LoginAsUserAsync("week5@example.com", "Week5 User");

    // Navigate to week 5
    for (int i = 0; i < 5; i++)
    {
        await calendarPage.NavigateNextWeekAsync();
    }

    var weekDisplay = await calendarPage.GetWeekDisplayTextAsync();
    weekDisplay.Should().NotBeEmpty();

    // Book a slot
    var targetSlot = DateTimeHelpers.GetDateWeeksFromNow(5, DayOfWeek.Monday, 9, 0);
    await calendarPage.BookSlotAsync(targetSlot);
    await Task.Delay(1000);

    // Assert
    var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
    isBooked.Should().BeTrue();
}
```

### Example: Test Error Message Content

```csharp
[Fact]
public async Task ErrorMessage_ContainsHelpfulText_WhenBookingFails()
{
    var loginHelper = new LoginHelper(Page, BaseUrl);
    var calendarPage = await loginHelper.LoginAsUserAsync("error-test@example.com", "Error Test");

    // Book first slot
    var firstSlot = DateTimeHelpers.GetNextMondayAt(9, 0);
    await calendarPage.BookSlotAsync(firstSlot);
    await Task.Delay(1000);

    // Try second slot on same day
    var secondSlot = DateTimeHelpers.GetNextMondayAt(10, 0);
    await calendarPage.BookSlotAsync(secondSlot);
    await Task.Delay(1000);

    // Assert error message
    var hasError = await calendarPage.HasErrorMessageAsync();
    hasError.Should().BeTrue();

    var errorText = await calendarPage.GetErrorMessageAsync();
    errorText.Should().Contain("already have a booking");
    errorText.Should().Contain("day");
}
```

---

## Common Test Patterns

### Pattern 1: Login → Action → Assert
```csharp
var loginHelper = new LoginHelper(Page, BaseUrl);
var calendarPage = await loginHelper.LoginAsUserAsync("user@example.com", "User");

await calendarPage.BookSlotAsync(targetSlot);
await Task.Delay(1000);

var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
isBooked.Should().BeTrue();
```

### Pattern 2: Multi-User Scenario
```csharp
var context1 = await PlaywrightFixture.Browser!.NewContextAsync(/* ... */);
var context2 = await PlaywrightFixture.Browser!.NewContextAsync(/* ... */);

var page1 = await context1.NewPageAsync();
var page2 = await context2.NewPageAsync();

try
{
    var calendar1 = await new LoginHelper(page1, BaseUrl).LoginAsUserAsync("user1@test.com", "User 1");
    var calendar2 = await new LoginHelper(page2, BaseUrl).LoginAsUserAsync("user2@test.com", "User 2");

    // Both users interact with calendar
    await calendar1.BookSlotAsync(slot1);
    await calendar2.BookSlotAsync(slot2);

    // Assert different outcomes
}
finally
{
    await page1.CloseAsync();
    await page2.CloseAsync();
    await context1.CloseAsync();
    await context2.CloseAsync();
}
```

### Pattern 3: Wait for AJAX
```csharp
await calendarPage.BookSlotAsync(targetSlot);

// Wait for network to settle
await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

// Or explicit delay
await Task.Delay(1000);

// Then assert
var isBooked = await calendarPage.IsSlotBookedByMeAsync(targetSlot);
```

---

## Troubleshooting Test Failures

### Symptom: "Element not found"

**Possible Causes:**
1. Selector is wrong
2. Page hasn't loaded yet
3. Element is in a different state

**Solutions:**
```csharp
// Add explicit wait
await Page.WaitForSelectorAsync("[data-testid='calendar-view']");

// Wait for network idle
await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

// Increase timeout
await Page.WaitForSelectorAsync(selector, new() { Timeout = 10000 });
```

### Symptom: Test passes sometimes, fails other times

**Cause:** Race condition or timing issue.

**Solution:**
```csharp
// Add explicit waits after async operations
await calendarPage.BookSlotAsync(targetSlot);
await Task.Delay(1000);  // Wait for AJAX to complete

// Or wait for specific element state
await Page.WaitForSelectorAsync(".booking-confirmation");
```

### Symptom: Test fails only in CI

**Cause:** Different timing in headless mode or CI environment.

**Solution:**
1. Download video from GitHub Actions
2. Increase timeouts
3. Add more explicit waits
4. Run locally with `Headless = true` to reproduce

---

## Next Steps

- Read full [README.md](README.md)
- Check [SETUP.md](SETUP.md) for installation
- Review [test files](Tests/) for more examples
