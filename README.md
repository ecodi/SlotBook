# SlotBook

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Pull Request Validation](https://github.com/yourusername/slotbook/actions/workflows/pull-request.yml/badge.svg)](https://github.com/yourusername/slotbook/actions/workflows/pull-request.yml)

A lightweight, self-service appointment booking system built with ASP.NET Core 9.0 MVC that eliminates the friction of manual appointment scheduling through phone calls and emails.

## Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Tech Stack](#tech-stack)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Configuration](#configuration)
- [Available Scripts](#available-scripts)
- [Project Scope](#project-scope)
- [Project Status](#project-status)
- [Architecture](#architecture)
- [Security](#security)
- [License](#license)

## Overview

SlotBook is a self-service appointment booking platform that allows users to:
- Authenticate via Google OAuth
- View available time slots in a weekly calendar format
- Book and manage appointments independently
- Navigate through past and future weeks
- Cancel their own reservations

The system is designed for simplicity, targeting up to 10 concurrent users with a 12-week booking window, single timezone (UTC), and file-based configuration.

## Features

### ✅ Core Functionality
- **Google OAuth Authentication**: Secure, passwordless authentication
- **Weekly Calendar View**: Intuitive color-coded interface
  - 🟢 Green: Your bookings
  - ⚪ White: Available slots
  - ⚫ Gray: Slots booked by others
- **One-Click Booking**: Book available slots instantly
- **One-Click Cancellation**: Cancel your bookings with ease
- **Conflict Resolution**: Optimistic locking prevents double-booking
- **Concurrency Handling**: Race condition prevention with graceful error messages
- **Idempotency**: Prevents duplicate bookings from double-clicks or network retries

### 🔒 Security Features
- Anti-CSRF tokens (built-in ASP.NET Core)
- XSS protection via automatic HTML encoding
- SQL injection prevention via EF Core parameterized queries
- HTTPS enforcement with HSTS headers
- Secure cookie-based session management

### ⚙️ Configuration
- Customizable slot length (e.g., 30 minutes)
- Configurable working hours (e.g., 9:00 AM - 5:00 PM)
- Configurable working days (e.g., Monday-Friday)
- 12-week booking window
- Time display format (12-hour or 24-hour)

### 🚫 Business Rules
- One booking per day per user
- Bookings only allowed for future dates (starting tomorrow)
- Bookings restricted to configured working hours and working days
- Past bookings are read-only

## Tech Stack

### Backend
- **Framework**: ASP.NET Core 9.0 MVC
- **Language**: C# with nullable reference types
- **Architecture**: MVC pattern with Dependency Injection
- **ORM**: Entity Framework Core 9.0
- **Database**: SQLite (file-based, zero-configuration)
- **Authentication**: Google OAuth 2.0 (`Microsoft.AspNetCore.Authentication.Google`)

### Frontend
- **View Engine**: Razor Views with Tag Helpers
- **CSS Framework**: Bootstrap (responsive, accessible components)
- **JavaScript**: Vanilla JavaScript for client-side interactivity

### Security & Concurrency
- Optimistic locking using EF Core `[Timestamp]` attribute
- Idempotency keys (GUID column with unique index)
- ASP.NET Core Cookie Authentication
- Built-in security middleware

### Configuration
- `appsettings.json` for environment-agnostic settings
- `appsettings.Development.json` for local overrides
- User Secrets for development credentials
- Environment Variables for production secrets
- IOptions pattern with startup validation

## Getting Started

### Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later
- [Git](https://git-scm.com/) for version control
- A [Google Cloud Platform](https://console.cloud.google.com/) account for OAuth credentials
- (Optional) [Visual Studio 2022](https://visualstudio.microsoft.com/) or [JetBrains Rider](https://www.jetbrains.com/rider/) for IDE support

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/slotbook.git
   cd slotbook
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Configure Google OAuth credentials**

   a. Create a Google OAuth 2.0 Client ID:
   - Go to [Google Cloud Console](https://console.cloud.google.com/)
   - Create a new project or select an existing one
   - Navigate to "APIs & Services" > "Credentials"
   - Click "Create Credentials" > "OAuth 2.0 Client ID"
   - Configure consent screen if prompted
   - Add authorized redirect URI: `https://localhost:5001/signin-google`
   - Copy the Client ID and Client Secret

   b. Store credentials using User Secrets:
   ```bash
   cd SlotBook
   dotnet user-secrets init
   dotnet user-secrets set "Authentication:Google:ClientId" "YOUR_CLIENT_ID"
   dotnet user-secrets set "Authentication:Google:ClientSecret" "YOUR_CLIENT_SECRET"
   ```

4. **Apply database migrations**
   ```bash
   dotnet ef database update --project SlotBook
   ```

5. **Run the application**
   ```bash
   dotnet run --project SlotBook
   ```

6. **Access the application**
   - Navigate to `https://localhost:5001` in your browser
   - Log in with your Google account

### Configuration

Edit `SlotBook/appsettings.json` to customize booking settings:

```json
{
  "BookingSettings": {
    "SlotLengthMinutes": 30,
    "WorkingHours": {
      "StartTime": "09:00",
      "EndTime": "17:00"
    },
    "WorkingDays": ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"],
    "TimeDisplayFormat": "24-hour",
    "MaxWeeksInFuture": 12
  },
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=slotbook.db"
  }
}
```

**Configuration Rules:**
- `SlotLengthMinutes`: Must be > 0 and ≤ 240 (4 hours)
- `StartTime`: Must be before `EndTime` (24-hour format)
- `WorkingDays`: Must contain at least one day
- `MaxWeeksInFuture`: Must be between 1 and 52
- `TimeDisplayFormat`: Either "12-hour" or "24-hour"

**Note**: Configuration changes require an application restart to take effect.

## Available Scripts

### Build and Run

```bash
# Restore NuGet packages
dotnet restore

# Build the solution
dotnet build

# Build in Release mode
dotnet build --configuration Release

# Run the application
dotnet run --project SlotBook

# Run with specific environment
dotnet run --project SlotBook --environment Production

# Watch mode (auto-restart on file changes)
dotnet watch run --project SlotBook
```

### Database Management

```bash
# Create a new migration
dotnet ef migrations add MigrationName --project SlotBook

# Apply migrations to database
dotnet ef database update --project SlotBook

# Remove last migration (if not applied)
dotnet ef migrations remove --project SlotBook

# Generate SQL script for migration
dotnet ef migrations script --project SlotBook
```

### Testing

```bash
# Run all tests
dotnet test

# Run unit tests only
dotnet test SlotBook.Tests/SlotBook.Tests.csproj

# Run integration tests only
dotnet test SlotBook.IntegrationTests/SlotBook.IntegrationTests.csproj

# Run E2E tests only
dotnet test SlotBook.E2ETests/SlotBook.E2ETests.csproj

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run tests in Release mode
dotnet test --configuration Release
```

### Code Quality

```bash
# Check code formatting
dotnet format --verify-no-changes

# Apply code formatting
dotnet format

# Clean build artifacts
dotnet clean
```

## Project Scope

### ✅ In Scope for MVP

- Google OAuth authentication
- Weekly calendar view with color-coded slots
- One-click booking for available slots
- One-click cancellation of own bookings
- Week-by-week navigation (past and future)
- Configuration of slot length, working hours, and working days
- Prevention of double-booking via optimistic locking
- Handling of concurrent booking conflicts
- Enforcement of 1 booking per day per user rule
- 12-week booking window
- Read-only view of current and past days
- Support for up to 10 concurrent users

### ❌ Out of Scope for MVP

- Admin panel and user management UI
- User roles and permissions
- Blocking slots for vacation, holidays, or breaks
- Email notifications and reminders
- Time-based cancellation restrictions
- Group appointments (multiple people per slot)
- Different types of appointments or services
- History export, statistics, and reports
- Integration with external calendars (Google Calendar, Outlook)
- User account deletion or deactivation
- Automatic data retention and cleanup policies
- Error logging and monitoring systems (future enhancement)
- Multiple timezone support
- Alternative authentication methods
- Mobile-specific optimizations

## Project Status

**Current Version**: MVP 1.0 (In Active Development)

### Completed Features
- ✅ Google OAuth authentication
- ✅ Weekly calendar view
- ✅ Booking and cancellation functionality
- ✅ Optimistic locking for concurrency control
- ✅ Configuration validation on startup
- ✅ Unit tests
- ✅ Integration tests
- ✅ E2E tests with Playwright
- ✅ CI/CD pipeline with GitHub Actions

### Performance Targets
- API requests: < 2 seconds (95th percentile)
- Calendar navigation: < 1 second
- UI feedback: < 100ms for button clicks
- Concurrent users: Up to 10 simultaneous users

### Success Metrics
- Authentication success rate: 100% for valid Google accounts
- Booking completion rate: 95%+ (excluding legitimate conflicts)
- Zero overbooking: 0% double-booking incidents
- Configuration validation: 100% of invalid configs caught on startup

## Architecture

### MVC Pattern
- **Models**: Domain entities (`Booking`, `User`), view models, validation logic
- **Views**: Razor templates for server-side rendering
- **Controllers**: HTTP request handling, business logic orchestration

### Database Schema
- **Users**: GoogleId, Email, DisplayName
- **Bookings**: SlotDate, SlotStartTime, RowVersion (optimistic locking), IdempotencyKey

### Key Design Decisions
1. **Optimistic Locking**: Prevents race conditions without database-level locks
2. **Idempotency Keys**: GUID-based unique constraint prevents duplicate bookings
3. **Server-Side Rendering**: Razor views for simplicity and SEO benefits
4. **SQLite**: Zero-configuration database perfect for MVP deployment
5. **Single Timezone (UTC)**: Simplifies scheduling logic for MVP

## Security

### Authentication
- Google OAuth 2.0 for secure, passwordless authentication
- Session-based authentication via ASP.NET Core cookies
- No password storage or management

### Data Protection
- All sensitive data encrypted in transit (HTTPS)
- SQL injection prevention via EF Core parameterized queries
- XSS protection via automatic HTML encoding in Razor
- CSRF tokens on all state-changing operations

### Input Validation
- Server-side validation on all user inputs
- Data Annotations for model validation
- Configuration validation on startup

### Best Practices
- Minimal data storage (no access tokens beyond session)
- Secure cookies (`SameSite=Strict`, `HttpOnly`, `Secure`)
- HSTS headers for HTTPS enforcement
- Regular dependency updates

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

**Built with ❤️ using ASP.NET Core 9.0**

*All times displayed in UTC*
