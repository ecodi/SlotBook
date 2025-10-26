# SlotBook - AI Development Rules

## Project Overview
SlotBook is a lightweight, self-service appointment booking system built with ASP.NET Core 9.0 MVC. The system allows users to authenticate via Google OAuth, view available time slots in a weekly calendar, and manage their reservations independently. The MVP targets up to 10 concurrent users with a 12-week booking window, single timezone (UTC), and file-based configuration.

## Tech Stack

### Backend
- **Framework**: ASP.NET Core 9.0 MVC
- **Language**: C#
- **Architecture**: MVC pattern with Dependency Injection
- **ORM**: Entity Framework Core
- **Database**: SQLite (file-based, zero-configuration)
- **Authentication**: Google OAuth 2.0 via `Microsoft.AspNetCore.Authentication.Google`

### Frontend
- **View Engine**: Razor Views with Tag Helpers
- **CSS Framework**: Bootstrap (responsive, accessible components)
- **JavaScript**: Vanilla JavaScript or lightweight libraries
- **Optional**: jQuery for AJAX and DOM manipulation

### Security & Concurrency
- Anti-CSRF tokens (built-in ASP.NET Core)
- XSS protection via automatic HTML encoding
- SQL injection prevention via EF Core parameterized queries
- Optimistic locking using EF Core `RowVersion` attribute
- Idempotency keys (GUID column with unique index)
- HTTPS enforcement with HSTS headers

### Configuration
- `appsettings.json` for environment-agnostic settings
- `appsettings.Development.json` for local overrides
- User Secrets for development credentials
- Environment Variables for production secrets
- IOptions pattern with `IValidateOptions<T>` for startup validation

## Core Architecture Principles

### 1. MVC Pattern
- **Models**: Domain entities, view models, validation logic
- **Views**: Razor templates for server-side rendering
- **Controllers**: Handle HTTP requests, orchestrate business logic, return views

### 2. Dependency Injection
- Register services in `Program.cs`
- Constructor injection for all dependencies
- Use interface abstractions for testability
- Scoped lifetime for DbContext, singleton for configuration

### 3. Entity Framework Core
- Code-First approach with migrations
- Use `[Timestamp]` for optimistic concurrency on Booking entity
- Unique constraints at database level (e.g., one booking per user per day)
- Handle `DbUpdateConcurrencyException` gracefully

## Business Rules Implementation

### Authentication
- Use Google OAuth exclusively (no fallback mechanism)
- Store user session via ASP.NET Core Cookie Authentication
- Redirect authenticated users to weekly calendar view
- Handle session expiration with clear messages and redirect to login

### Concurrency Handling
- Use optimistic locking with `RowVersion`
- Catch `DbUpdateConcurrencyException` when saving

## API Design Patterns

### Request/Response Patterns
- Use DTOs (Data Transfer Objects) for API requests/responses
- Return structured JSON for AJAX calls: `{ success: bool, message: string, data: object }`
- Use HTTP status codes correctly:
  - 200 OK for success
  - 400 Bad Request for validation errors
  - 409 Conflict for double-booking or concurrency conflicts
  - 401 Unauthorized for authentication failures

## Frontend Implementation

### User Interactions
- Disable clicked buttons immediately to prevent double-clicks
- Show loading indicators during API calls
- Optimistic UI updates with rollback on errors

### Error Handling
- Display error messages clearly (e.g., toast notifications or inline alerts)
- Handle network failures with retry suggestions
- Show validation errors near relevant form fields

## Code Quality Standards

### Naming Conventions
- PascalCase for classes, methods, properties, public fields
- camelCase for local variables, private fields (prefixed with `_`)
- Meaningful names: `CreateBookingAsync`, not `Create` or `DoStuff`
- Avoid abbreviations except standard ones (e.g., `Id`, `Dto`, `Utc`)

### Async/Await
- All I/O operations (database, HTTP) must be async
- Controller actions return `Task<IActionResult>` or `Task<IActionResult<T>>`
- Use `ConfigureAwait(false)` in library code (not controllers)
- Suffix async methods with `Async` (e.g., `GetBookingsAsync`)

### Error Handling
- Use try-catch blocks for expected exceptions (e.g., `DbUpdateConcurrencyException`)
- Let unexpected exceptions bubble up to global exception handler middleware
- Log errors with structured logging (`ILogger<T>`)
- Return user-friendly error messages, never expose stack traces in production

### Validation
- Use Data Annotations on models for basic validation
- Use FluentValidation for complex business rules
- Validate configuration on startup with `IValidateOptions<T>`
- Perform server-side validation even if client-side validation exists

### Testing
- Unit tests with xUnit
- Mock dependencies with Moq
- Integration tests for controllers with in-memory database
- Test edge cases: race conditions, boundary values, invalid inputs

## Database Guidelines

### Migrations
- Create migration for each schema change: `dotnet ef migrations add MigrationName`
- Review generated migration code before applying
- Apply migrations on startup in development: `context.Database.Migrate()`
- Use deployment scripts for production migrations

### Queries
- Use `AsNoTracking()` for read-only queries to improve performance
- Use `.Include()` for eager loading related entities
- Filter queries at database level, not in-memory

## Security Best Practices

### Authentication & Authorization
- Require authentication for all routes except login page
- Use `[Authorize]` attribute on controllers/actions
- Store minimal user data (GoogleId, Email, DisplayName)
- Do not store Google access tokens beyond session duration

### Input Validation
- Never trust user input; validate all incoming data
- Use parameterized queries (automatic with EF Core)
- Sanitize HTML output (automatic with Razor)
- Validate idempotency keys are valid GUIDs

### HTTPS & Headers
- Enforce HTTPS in production via middleware
- Set HSTS headers for browsers
- Use secure cookies (`SameSite=Strict`, `HttpOnly`, `Secure`)
- Add `X-Content-Type-Options: nosniff` header

## Configuration Schema

### appsettings.json Example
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
  "Authentication": {
    "Google": {
      "ClientId": "your-client-id.apps.googleusercontent.com"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=slotbook.db"
  }
}
```

### Validation Rules
- `SlotLengthMinutes`: Must be > 0 and <= 240 (4 hours)
- `StartTime`: Must be before `EndTime`
- `WorkingDays`: Must contain at least one day
- `MaxWeeksInFuture`: Must be between 1 and 52

## Development Workflow

### Initial Setup
1. Clone repository
2. Run `dotnet restore` to install NuGet packages
3. Configure User Secrets for Google OAuth credentials
4. Run `dotnet ef database update` to create database
5. Run `dotnet run` to start application

### Adding Features
1. Create/update domain models
2. Generate EF Core migration if schema changed
3. Implement controller actions with business logic
4. Create/update Razor views
5. Add JavaScript for client-side interactivity

### Code Review Checklist
- [ ] Authentication required on protected routes?
- [ ] Input validation present and tested?
- [ ] Async/await used for I/O operations?
- [ ] Error handling with user-friendly messages?
- [ ] Configuration validated on startup?
- [ ] No sensitive data logged or exposed?
- [ ] Code follows naming conventions?

## Performance Considerations

### MVP Scope
- Support up to 10 concurrent users
- No caching layer required
- No queueing mechanisms
- Simple database without complex indexing strategies

### Response Time Targets
- API requests: < 2 seconds (95th percentile)
- Calendar navigation: < 1 second
- UI feedback: < 100ms for button clicks

## Deployment Guidelines

### Minimal Deployment
- .NET 9 Runtime installed
- SQLite database file (auto-created if not exists)
- `appsettings.Production.json` with production config
- Environment variables for secrets

---

**Version**: 1.0
**Last Updated**: 2025-10-26
**Project**: SlotBook MVP
