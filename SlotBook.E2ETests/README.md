# SlotBook E2E Tests

End-to-end tests for SlotBook using Playwright for .NET.

## Overview

This test suite verifies complete user workflows by automating a real browser to interact with the SlotBook application. Unlike integration tests that test backend APIs directly, E2E tests validate the entire stack including:

- Frontend UI (Razor views, JavaScript)
- Backend API endpoints
- Database interactions
- User authentication flow
- Concurrent user scenarios

## Architecture

### Technology Stack
- **Playwright for .NET** - Browser automation framework
- **xUnit** - Test runner
- **FluentAssertions** - Fluent assertion library
- **WebApplicationFactory** - In-process test server

### Test Structure

```
SlotBook.E2ETests/
├── Fixtures/
│   ├── PlaywrightFixture.cs          # Manages browser lifecycle
│   ├── E2EWebApplicationFactory.cs   # Test server configuration
│   └── E2ETestBase.cs                 # Base class for all E2E tests
├── Infrastructure/
│   └── TestAuthController.cs         # Test-only authentication endpoint
├── PageObjects/
│   ├── BasePage.cs                    # Base page object with common methods
│   ├── LoginHelper.cs                 # Authentication helpers
│   └── CalendarPage.cs                # Calendar page interactions
├── Helpers/
│   └── DateTimeHelpers.cs             # Date/time utilities for tests
└── Tests/
    ├── LoginFlowTests.cs              # Authentication tests
    ├── BookingFlowTests.cs            # Booking workflow tests
    ├── CancellationFlowTests.cs       # Cancellation tests
    ├── ConcurrencyTests.cs            # Concurrent user scenarios
    └── CalendarNavigationTests.cs     # Calendar navigation tests
```

## Setup

### Prerequisites

1. .NET 9.0 SDK
2. Playwright browsers (installed automatically)

### First-Time Setup

1. **Restore NuGet packages:**
   ```bash
   dotnet restore SlotBook.E2ETests/
   ```

2. **Build the test project:**
   ```bash
   dotnet build SlotBook.E2ETests/
   ```

3. **Install Playwright browsers:**

   **Windows:**
   ```powershell
   cd SlotBook.E2ETests
   .\bin\Debug\net9.0\playwright.ps1 install
   ```

   **Linux/macOS (requires PowerShell Core):**
   ```bash
   cd SlotBook.E2ETests
   pwsh bin/Debug/net9.0/playwright.ps1 install --with-deps chromium
   ```

   > **Note**: On Windows, use `.\` (dot-slash) to run PowerShell scripts. If you get "pwsh is not recognized", this is expected - Windows uses `.\` or `powershell` instead of `pwsh`.

## Running Tests

### Run all E2E tests

```bash
dotnet test SlotBook.E2ETests/
```

### Run specific test class

```bash
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~BookingFlowTests"
```

### Run single test

```bash
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~User_CanBookAvailableSlot_AndSeesConfirmation"
```

### Run with detailed output

```bash
dotnet test SlotBook.E2ETests/ --logger "console;verbosity=detailed"
```

### Run in headful mode (see browser)

Temporarily modify `PlaywrightFixture.cs`:

```csharp
Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
{
    Headless = false,  // Changed from true
    SlowMo = 500       // Slow down actions to see what's happening
});
```

## Test Authentication

E2E tests use a **test authentication endpoint** instead of real Google OAuth:

- **Endpoint**: `/test-login?email={email}&name={name}`
- **Controller**: `TestAuthController` (only enabled in Testing environment)
- **Security**: Only works when `ASPNETCORE_ENVIRONMENT=Testing`

### How It Works

1. Test calls `LoginHelper.LoginAsUserAsync(email, name)`
2. Navigates to `/test-login?email=X&name=Y`
3. `TestAuthController` creates authenticated session (cookie)
4. User is redirected to `/Calendar` with valid authentication
5. All subsequent requests use the authentication cookie

This approach:
- ✅ Creates **real** authentication sessions (same as production)
- ✅ Tests your app's authorization logic
- ✅ Allows **multi-user scenarios** (different emails)
- ✅ Fast and reliable (no external dependencies)
- ❌ Doesn't test Google OAuth UI (not needed for E2E)

## Test Coverage

### Login Flow (`LoginFlowTests.cs`)
- ✅ User can login and see calendar (US-001)
- ✅ User can logout
- ✅ Multiple users can login simultaneously

### Booking Flow (`BookingFlowTests.cs`)
- ✅ User can book available slot (US-008)
- ✅ User cannot book two slots on same day (US-009)
- ✅ User can book slots on different days
- ✅ Slot colors display correctly based on status (US-007)

### Cancellation Flow (`CancellationFlowTests.cs`)
- ✅ User can cancel own booking (US-016)
- ✅ Canceled slot becomes immediately available to other users (US-018)
- ✅ User can rebook slot after canceling

### Concurrency (`ConcurrencyTests.cs`)
- ✅ Two users booking same slot - only one succeeds (US-014, US-015)
- ✅ Multiple users can book different slots concurrently
- ✅ User with multiple tabs cannot book twice on same day (US-026)

### Calendar Navigation (`CalendarNavigationTests.cs`)
- ✅ User can navigate forward through future weeks (US-005)
- ✅ User can navigate backward through past weeks (US-006)
- ✅ User cannot navigate beyond 12 weeks (US-011)
- ✅ Week display shows correct date range

## Debugging

### View Browser Actions

Set `Headless = false` in `PlaywrightFixture.cs` to see the browser.

### Slow Down Tests

Set `SlowMo = 500` (milliseconds) to slow down each action.

### Screenshots

Call `await TakeScreenshotAsync("debug")` in any test to capture the current page state.

Screenshots are saved to `screenshots/` directory.

### Videos

Videos are automatically recorded for all tests. Find them in `videos/` directory after test run.

### Console Logs

Browser console logs are automatically printed to test output:

```
[Browser Console] Booking slot...
[Browser Console] Booking confirmed!
```

### Playwright Inspector

For interactive debugging:

```bash
PWDEBUG=1 dotnet test SlotBook.E2ETests/ --filter "YourTestName"
```

This opens Playwright Inspector where you can step through actions, inspect the DOM, and record test scripts.

## CI/CD Integration

### GitHub Actions

E2E tests run automatically on:
- Push to `master`, `main`, or `develop`
- Pull requests
- Manual workflow dispatch

See `.github/workflows/e2e-tests.yml` for configuration.

### Artifacts

When tests run in CI:
- ✅ Test results (TRX format)
- ✅ Screenshots (on failure)
- ✅ Videos (always)

Access artifacts from the GitHub Actions run summary.

## Troubleshooting

### "Playwright browsers not found"

**Solution**: Run browser installation:
```bash
pwsh bin/Debug/net9.0/playwright.ps1 install
```

### "Unable to connect to https://localhost:5001"

**Issue**: WebApplicationFactory not starting correctly.

**Solution**: Check that `E2EWebApplicationFactory` is configured with `UseUrls("https://localhost:5001")`.

### "Element not found" errors

**Issue**: Selector doesn't match or page hasn't loaded.

**Solutions**:
1. Add `await Page.WaitForLoadStateAsync(LoadState.NetworkIdle)`
2. Increase timeout: `await Page.WaitForSelectorAsync(selector, new() { Timeout = 10000 })`
3. Check that `data-testid` attributes exist in Razor views

### Tests pass locally but fail in CI

**Common causes**:
1. **Timing issues**: Add explicit waits (`Task.Delay()` or `WaitForLoadStateAsync`)
2. **Database state**: Ensure each test uses unique test data (different emails)
3. **Browser differences**: CI uses Chromium in headless mode

**Debug CI failures**:
1. Download video artifacts from failed GitHub Actions run
2. Check test output logs for errors
3. Run locally with `Headless = true` to reproduce CI environment

## Best Practices

### ✅ DO

- Use Page Object Model for reusable page interactions
- Use `data-testid` attributes for stable selectors
- Use unique emails for each test to avoid conflicts
- Add explicit waits for AJAX/async operations
- Clean up browser contexts in `finally` blocks

### ❌ DON'T

- Don't use brittle CSS selectors (prefer `data-testid`)
- Don't share state between tests
- Don't rely on timing without explicit waits
- Don't test Google OAuth UI (out of scope)

## Additional Resources

- [Playwright .NET Documentation](https://playwright.dev/dotnet/)
- [xUnit Documentation](https://xunit.net/)
- [SlotBook PRD](.ai/prd.md)
- [Integration Tests](../SlotBook.IntegrationTests/README.md)
