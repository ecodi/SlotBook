# SlotBook Technical Stack

## Backend - ASP.NET Core MVC
- **ASP.NET Core 9.0**  provides a robust, mature web framework with excellent performance
- **MVC Pattern** ensures clean separation of concerns (Models, Views, Controllers) and maintainable codebase
- Built-in **Dependency Injection** simplifies testing and promotes loose coupling
- **Middleware Pipeline** handles cross-cutting concerns (authentication, error handling, logging)
- **Razor Views** with Tag Helpers provide server-side rendering with clean, maintainable syntax
- **Data Annotations** and **FluentValidation** for robust input validation
- **Configuration System** (appsettings.json) supports environment-specific settings and user secrets

## Database - SQLite with Entity Framework Core
- **SQLite** provides zero-configuration, file-based relational database perfect for MVP deployment
- **Entity Framework Core** serves as the ORM layer, eliminating boilerplate data access code
- **Code-First Migrations** enable version-controlled schema management
- **Optimistic Concurrency** via `[Timestamp]` attribute prevents double-booking race conditions
- **Transaction Support** ensures data consistency for complex operations
- **Easy Migration Path**: EF Core abstractions allow switching to SQL Server/PostgreSQL with minimal code changes when scaling requirements increase

## Authentication - Google OAuth 2.0
- **Microsoft.AspNetCore.Authentication.Google** NuGet package provides first-party OAuth integration
- **Cookie-based Session Management** via ASP.NET Core Identity for persistent authentication
- Delegates identity management to Google, eliminating password storage and security risks
- Simple configuration in `Program.cs` with client ID and secret from Google Cloud Console

## Frontend - Server-Side Rendered UI
- **Razor Pages/Views** for semantic HTML generation with C# logic integration
- **Bootstrap** for responsive, accessible component styling
- **Vanilla JavaScript** or lightweight libraries for interactive calendar UI
- **jQuery** (optional) for simplified AJAX calls and DOM manipulation if needed

## Security Features
- **Anti-CSRF Tokens** automatically generated and validated by ASP.NET Core
- **XSS Protection** via automatic HTML encoding in Razor views
- **SQL Injection Prevention** through EF Core parameterized queries
- **HTTPS Enforcement** via middleware (HSTS headers)
- **Idempotency Keys** implemented as GUID column with unique index to prevent duplicate bookings

## Concurrency and Conflict Resolution
- **Optimistic Locking** using EF Core's `RowVersion` for conflict detection
- **DbUpdateConcurrencyException Handling** provides graceful error messages to users
- **Unique Constraints** on database level (e.g., one booking per user per day)

## Configuration Management
- **appsettings.json** for environment-agnostic settings (working hours, slot length, working days)
- **appsettings.Development.json** for local development overrides
- **User Secrets** for sensitive data (Google OAuth credentials) during development
- **Environment Variables** for production secrets (Azure App Service, Docker, etc.)
- **IOptions Pattern** with `IValidateOptions<T>` for startup configuration validation

## Development Tools
- **Git** for version control
- **Swagger/OpenAPI** (via Swashbuckle) for API documentation if REST endpoints are needed
- **xUnit** for unit and integration testing (future enhancement)
- **Moq** for mocking dependencies in tests

## Deployment and Hosting Options
- **Self-Hosted** on Windows Server or Linux via Kestrel web server
- **Docker** containerization for consistent deployment across environments
- **Minimal Requirements**: .NET 9 Runtime + SQLite file

## CI/CD Pipeline (Recommended)
- **GitHub Actions** for automated builds and deployments
- **Docker Build** stage for containerized deployments
- **Automated Testing** stage
- **Secrets Management** via GitHub Secrets
