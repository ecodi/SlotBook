# E2E Tests - Quick Setup Guide

## Installation Steps

### 1. Install Playwright Browsers

After building the project for the first time, install Playwright browsers:

**Windows (PowerShell):**
```powershell
cd SlotBook.E2ETests
dotnet build
.\bin\Debug\net9.0\playwright.ps1 install
```

**Linux/macOS (requires PowerShell Core):**
```bash
cd SlotBook.E2ETests
dotnet build
pwsh bin/Debug/net9.0/playwright.ps1 install --with-deps chromium
```

> **Note for Windows users**: Use `.\` (dot-slash) to run the script directly, or use `powershell bin\Debug\net9.0\playwright.ps1 install` if you prefer.

This downloads Chromium browser (~150MB) used for testing.

### 2. Verify Installation

Run a simple test to verify everything works:

```bash
dotnet test SlotBook.E2ETests/ --filter "FullyQualifiedName~User_CanLoginWithTestEndpoint_AndSeesCalendar"
```

Expected output:
```
✅ Passed! - SlotBook.E2ETests (1 test in ~5s)
```

### 3. Run All E2E Tests

```bash
dotnet test SlotBook.E2ETests/
```

Expected: All tests pass (~30-60 seconds total).

## First Test Run Checklist

- [ ] .NET 9.0 SDK installed
- [ ] Project builds successfully (`dotnet build SlotBook.E2ETests/`)
- [ ] Playwright browsers installed (`playwright.ps1 install`)
- [ ] Main SlotBook app builds successfully
- [ ] Environment variable `ASPNETCORE_ENVIRONMENT=Testing` is set (automatic in test runs)

## Debugging Tips

### See the Browser in Action

Edit `SlotBook.E2ETests/Fixtures/PlaywrightFixture.cs`:

```csharp
Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
{
    Headless = false,  // Change to false
    SlowMo = 500       // Slow down to see actions
});
```

Then run a test:
```bash
dotnet test SlotBook.E2ETests/ --filter "BookingFlowTests"
```

You'll see Chrome opening and executing test actions!

### View Videos

After running tests, check `SlotBook.E2ETests/videos/` for recordings of each test.

## Common Issues

### ❌ "Playwright executable not found"

**Fix**: Run `playwright.ps1 install` from the correct directory:

```powershell
cd SlotBook.E2ETests
dotnet build
.\bin\Debug\net9.0\playwright.ps1 install
```

### ❌ "pwsh is not recognized"

**Fix**: On Windows, use `.\` directly or `powershell` instead of `pwsh`:

```powershell
.\bin\Debug\net9.0\playwright.ps1 install
```

### ❌ "Port 5001 already in use"

**Fix**: Kill any existing processes on port 5001:

**Windows:**
```powershell
netstat -ano | findstr :5001
taskkill /PID <PID> /F
```

**Linux/macOS:**
```bash
lsof -ti:5001 | xargs kill
```

### ❌ Tests timeout or hang

**Fix**:
1. Increase timeouts in `E2ETestBase.cs`
2. Add explicit waits: `await Task.Delay(1000)`
3. Check if `await Page.WaitForLoadStateAsync(LoadState.NetworkIdle)` is needed

## Next Steps

- Read full [README.md](README.md) for detailed documentation
- Explore [PageObjects/](PageObjects/) to understand test structure
- Check [Tests/](Tests/) for examples of different test scenarios
- Review [PRD](.ai/prd.md) for user stories being tested

## Questions?

- Open an issue in the repository
- Check Playwright documentation: https://playwright.dev/dotnet/
