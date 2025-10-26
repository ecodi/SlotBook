# Controllers Actions Plan

## 1. Controllers

### 1.1 AuthController
**Purpose**: Manages user authentication lifecycle using Google OAuth 2.0.

**Base Route**: `/Auth`

**Responsibilities**:
- Initiates Google OAuth challenge
- Handles OAuth callback and user creation/retrieval
- Manages user session (login/logout)
- Updates LastLoginAt timestamp on successful authentication

### 1.2 CalendarController
**Purpose**: Manages calendar display and booking operations.

**Base Route**: `/Calendar`

**Authorization**: All actions require authentication (`[Authorize]` attribute)

**Responsibilities**:
- Displays weekly calendar view with slot status
- Handles booking creation with business rule validation
- Handles booking cancellation
- Enforces concurrency control and idempotency
- Provides calendar navigation (previous/next week)

### 1.3 HomeController
**Purpose**: Public-facing pages and error handling.

**Base Route**: `/`

**Responsibilities**:
- Displays landing page for unauthenticated users
- Provides error pages with user-friendly messages

---

## 2. Actions

### 2.1 AuthController Actions

#### 2.1.1 Login (GET)
**Route**: `GET /Auth/Login`

**Authorization**: None (public)

**Purpose**: Initiates Google OAuth authentication challenge.

**Response**: HTTP 302 redirect to Google OAuth consent screen.

**Implementation Notes**:
- Uses `ChallengeAsync` with Google authentication scheme
- Sets return URL to `/Calendar/Index` after successful authentication

---

#### 2.1.2 GoogleResponse (GET)
**Route**: `GET /Auth/GoogleResponse` (OAuth callback)

**Authorization**: Implicit (OAuth middleware handles authentication)

**Purpose**: Handles Google OAuth callback, creates or retrieves user record, and establishes session.

**Request**: OAuth authorization code (handled by middleware)

**Response**: HTTP 302 redirect to `/Calendar/Index`

**Business Logic**:
1. Extract user claims from OAuth response (GoogleId, Email, Name)
2. Query database for existing user by GoogleId
3. If user exists:
   - Update `LastLoginAt` timestamp to current UTC time
4. If user does not exist:
   - Create new User record with:
     - GoogleId (from OAuth)
     - Email (from OAuth)
     - Name (from OAuth)
     - CreatedAt (auto-set by database default)
     - LastLoginAt (current UTC time)
5. Sign in user with cookie authentication
6. Redirect to calendar view

**Error Handling**:
- OAuth denial: Redirect to home with error message "Authentication failed"
- Database error: Log error, display generic error page

**Validation**:
- GoogleId must not be null or empty
- Email must not be null or empty
- Name must not be null or empty

---

#### 2.1.3 Logout (GET/POST)
**Route**: `GET /Auth/Logout` or `POST /Auth/Logout`

**Authorization**: Required (authenticated users only)

**Purpose**: Signs out user and terminates session.

**Response**: HTTP 302 redirect to `/` (home page)

**Implementation Notes**:
- Calls `SignOutAsync` with cookie authentication scheme
- Clears authentication cookie
- Does NOT revoke Google OAuth tokens (not required for MVP)

---

### 2.2 CalendarController Actions

#### 2.2.1 Index (GET)
**Route**: `GET /Calendar/Index` or `GET /Calendar`

**Authorization**: Required

**Query Parameters**:
- `weekOffset` (optional, default: 0): Integer offset from current week (e.g., -1 for last week, +1 for next week)

**Purpose**: Displays weekly calendar with slot status and user bookings.

**Response**: Razor view with calendar data model

**Response Model (ViewModel)**:
```csharp
public class CalendarViewModel
{
    public DateTime WeekStartDate { get; set; }          // Monday of displayed week
    public DateTime WeekEndDate { get; set; }            // Sunday of displayed week
    public List<DayViewModel> Days { get; set; }         // 7 days (Mon-Sun)
    public int CurrentWeekOffset { get; set; }           // For navigation
    public bool CanNavigatePrevious { get; set; }        // False if showing past beyond limit
    public bool CanNavigateNext { get; set; }            // False if showing week 12
    public string TimeDisplayFormat { get; set; }        // "12-hour" or "24-hour"
}

public class DayViewModel
{
    public DateTime Date { get; set; }
    public string DayName { get; set; }                  // "Monday", "Tuesday", etc.
    public bool IsToday { get; set; }
    public bool IsPast { get; set; }
    public bool IsWorkingDay { get; set; }               // Based on configuration
    public List<SlotViewModel> Slots { get; set; }
}

public class SlotViewModel
{
    public DateTime SlotDateTime { get; set; }
    public string DisplayTime { get; set; }              // "9:00 AM" or "09:00"
    public SlotStatus Status { get; set; }               // Available, MyBooking, Taken
    public int? BookingId { get; set; }                  // Null if not booked
    public bool IsClickable { get; set; }                // False for past/current day slots
}

public enum SlotStatus
{
    Available,      // White, clickable
    MyBooking,      // Green, cancelable
    Taken,          // Gray, not clickable
    Disabled        // Light gray, past/current day
}
```

**Business Logic**:
1. **Calculate Week Boundaries**:
   - Get current date (UTC)
   - Add `weekOffset` weeks
   - Find Monday of that week (WeekStartDate)
   - Find Sunday of that week (WeekEndDate)
   - Enforce 12-week future limit: If WeekStartDate > (Today + 12 weeks), return error or cap at week 12

2. **Generate Time Slots**:
   - For each day in week (Mon-Sun):
     - Generate slots from WorkingHoursStart to WorkingHoursEnd with SlotLengthMinutes intervals
     - Example: 9:00, 9:30, 10:00, ..., 16:30 (16 slots if 9-17 and 30-min slots)

3. **Query Bookings**:
   - Fetch all bookings where `SlotDateTime BETWEEN WeekStartDate AND WeekEndDate`
   - Include User entity for each booking (`.Include(b => b.User)`)

4. **Assign Slot Status**:
   - For each slot:
     - If SlotDateTime <= Current DateTime: Status = Disabled
     - Else if booking exists with SlotDateTime AND booking.UserId == CurrentUserId: Status = MyBooking, set BookingId
     - Else if booking exists with SlotDateTime: Status = Taken
     - Else if SlotDateTime is on non-working day: Status = Disabled (or exclude from view)
     - Else: Status = Available

5. **Format Display Times**:
   - If TimeDisplayFormat == "12-hour": "9:00 AM", "1:30 PM"
   - If TimeDisplayFormat == "24-hour": "09:00", "13:30"

**Validation**:
- `weekOffset` must be between -52 and +12 (reasonable past/future limits)

**Error Handling**:
- Invalid weekOffset: Default to current week (offset 0)
- Database query failure: Display error page

---

#### 2.2.2 Book (POST)
**Route**: `POST /Calendar/Book`

**Authorization**: Required

**Content-Type**: `application/json`

**Request Body**:
```json
{
  "slotDateTime": "2025-10-28T10:00:00",
  "idempotencyKey": "123e4567-e89b-12d3-a456-426614174000"
}
```

**Request DTO**:
```csharp
public class BookSlotRequest
{
    [Required]
    public DateTime SlotDateTime { get; set; }

    [Required]
    public Guid IdempotencyKey { get; set; }
}
```

**Response**:
```json
{
  "success": true,
  "message": "Slot booked successfully!",
  "bookingId": 123
}
```

**Response DTO**:
```csharp
public class BookingResponse
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public int? BookingId { get; set; }       // Null on failure
}
```

**Business Logic**:
1. **Idempotency Check**:
   - Query database for existing booking with matching IdempotencyKey
   - If exists: Return success response with existing BookingId (treat as duplicate request)

2. **Validation** (in order):
   - **Future Date**: SlotDateTime > DateTime.UtcNow
     - Error: "Cannot book slots in the past or current time"
   - **Booking Window**: SlotDateTime <= (DateTime.UtcNow + 12 weeks)
     - Error: "Cannot book slots beyond 12 weeks in the future"
   - **Working Hours**: SlotDateTime.Hour >= WorkingHoursStart AND < WorkingHoursEnd
     - Error: "Slot is outside working hours"
   - **Working Days**: SlotDateTime.DayOfWeek is in configured WorkingDays
     - Error: "Slot is on a non-working day"
   - **Slot Boundary**: SlotDateTime minutes align with slot length (e.g., :00 or :30 for 30-min slots)
     - Error: "Invalid slot time"
   - **One Booking Per Day**: Query bookings for current user on DATE(SlotDateTime)
     - Error: "You already have a booking on this day"
   - **Slot Availability**: Query bookings where SlotDateTime matches exactly
     - Error: "This slot is already taken"

3. **Create Booking**:
   - Create new Booking entity:
     - UserId = Current authenticated user ID
     - SlotDateTime = Request SlotDateTime (UTC)
     - IdempotencyKey = Request IdempotencyKey
     - RowVersion (auto-managed by EF Core)
   - Save to database with `SaveChangesAsync()`

4. **Success Response**:
   - Return `{ success: true, message: "...", bookingId: X }`

**Error Handling**:
- **DbUpdateException with unique constraint violation on SlotDateTime**:
  - Cause: Race condition (another user booked the slot simultaneously)
  - Response: `{ success: false, message: "This slot was just booked by another user" }` (HTTP 409 Conflict)

- **DbUpdateException with unique constraint violation on IdempotencyKey**:
  - Cause: Duplicate request with same idempotency key but different slot
  - Response: `{ success: false, message: "Duplicate booking request detected" }` (HTTP 409 Conflict)

- **DbUpdateConcurrencyException**:
  - Cause: Optimistic locking conflict (unlikely in booking creation, but handle for safety)
  - Response: `{ success: false, message: "Booking conflict occurred, please try again" }` (HTTP 409 Conflict)

- **Validation Errors**:
  - Response: `{ success: false, message: "[specific validation message]" }` (HTTP 400 Bad Request)

- **Generic Exception**:
  - Log error with details
  - Response: `{ success: false, message: "An error occurred while booking the slot" }` (HTTP 500 Internal Server Error)

**HTTP Status Codes**:
- 200 OK: Successful booking (including idempotent duplicates)
- 400 Bad Request: Validation errors
- 409 Conflict: Race condition or constraint violation
- 500 Internal Server Error: Unexpected errors

**Security**:
- Validate that UserId comes from authenticated session, NOT from request body
- Anti-CSRF token validation (if using form post; not needed for AJAX with JSON)

---

#### 2.2.3 Cancel (POST)
**Route**: `POST /Calendar/Cancel`

**Authorization**: Required

**Content-Type**: `application/json`

**Request Body**:
```json
{
  "bookingId": 123
}
```

**Request DTO**:
```csharp
public class CancelBookingRequest
{
    [Required]
    public int BookingId { get; set; }
}
```

**Response**:
```json
{
  "success": true,
  "message": "Booking canceled successfully!"
}
```

**Response DTO**:
```csharp
public class CancellationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; }
}
```

**Business Logic**:
1. **Query Booking**:
   - Fetch booking by BookingId with `.Include(b => b.User)` (optional, for logging)
   - If not found: Return error "Booking not found"

2. **Authorization Check**:
   - Verify booking.UserId == Current authenticated user ID
   - If mismatch: Return error "You can only cancel your own bookings" (HTTP 403 Forbidden)

3. **Past Booking Check**:
   - If booking.SlotDateTime <= DateTime.UtcNow: Return error "Cannot cancel past bookings"

4. **Delete Booking**:
   - Remove booking from database context
   - Call `SaveChangesAsync()`

5. **Success Response**:
   - Return `{ success: true, message: "Booking canceled successfully!" }`

**Error Handling**:
- **Booking Not Found**:
  - Response: `{ success: false, message: "Booking not found" }` (HTTP 404 Not Found)

- **Unauthorized Cancellation**:
  - Response: `{ success: false, message: "You can only cancel your own bookings" }` (HTTP 403 Forbidden)

- **Past Booking**:
  - Response: `{ success: false, message: "Cannot cancel past bookings" }` (HTTP 400 Bad Request)

- **DbUpdateConcurrencyException**:
  - Cause: Booking was already deleted by another request
  - Response: `{ success: false, message: "Booking no longer exists" }` (HTTP 409 Conflict)

- **Generic Exception**:
  - Log error
  - Response: `{ success: false, message: "An error occurred while canceling the booking" }` (HTTP 500 Internal Server Error)

**HTTP Status Codes**:
- 200 OK: Successful cancellation
- 400 Bad Request: Validation errors (past booking)
- 403 Forbidden: Authorization failure
- 404 Not Found: Booking does not exist
- 409 Conflict: Concurrency conflict
- 500 Internal Server Error: Unexpected errors

**Security**:
- CRITICAL: Always verify booking.UserId matches authenticated user
- Prevent users from canceling others' bookings

---

### 2.3 HomeController Actions

#### 2.3.1 Index (GET)
**Route**: `GET /` or `GET /Home/Index`

**Authorization**: None (public)

**Purpose**: Displays landing page with login call-to-action.

**Response**: Razor view with welcome message and "Login with Google" button

**Conditional Logic**:
- If user is authenticated: Redirect to `/Calendar/Index`
- Else: Show landing page

---

#### 2.3.2 Error (GET)
**Route**: `GET /Home/Error`

**Authorization**: None

**Purpose**: Displays user-friendly error page.

**Query Parameters**:
- `statusCode` (optional): HTTP status code for customized error messages

**Response**: Razor view with error details (no stack traces in production)

---

## 3. Authentication and Authorization

### 3.1 Authentication Mechanism
- **Provider**: Google OAuth 2.0 via `Microsoft.AspNetCore.Authentication.Google`
- **Session Storage**: ASP.NET Core Cookie Authentication
- **Token Storage**: No OAuth tokens stored beyond session duration (MVP simplification)

### 3.2 Configuration
**Location**: `appsettings.json` and User Secrets

```json
{
  "Authentication": {
    "Google": {
      "ClientId": "stored-in-user-secrets-or-env-var",
      "ClientSecret": "stored-in-user-secrets-or-env-var"
    }
  }
}
```

**Development**: Use `dotnet user-secrets` to store ClientId and ClientSecret

**Production**: Use environment variables or Azure Key Vault

### 3.3 Authorization Rules

#### Public Routes (No Authentication Required)
- `GET /`
- `GET /Home/Index`
- `GET /Home/Error`
- `GET /Auth/Login`

#### Protected Routes (Authentication Required)
- `GET /Auth/Logout`
- `GET /Calendar/Index`
- `POST /Calendar/Book`
- `POST /Calendar/Cancel`

**Implementation**:
- Apply `[Authorize]` attribute at controller level for CalendarController
- Apply `[Authorize]` attribute at action level for AuthController.Logout

### 3.4 Session Management
- **Cookie Name**: `.AspNetCore.Cookies` (default)
- **Cookie Attributes**:
  - `HttpOnly`: true (prevent XSS access)
  - `Secure`: true (HTTPS only)
  - `SameSite`: Strict (CSRF protection)
- **Session Timeout**: 14 days (sliding expiration)
- **Expiration Handling**: Redirect to `/Auth/Login` on expired session

### 3.5 User Identity Claims
Claims stored in authentication cookie:
- `ClaimTypes.NameIdentifier`: User.Id (database primary key)
- `ClaimTypes.Email`: User.Email
- `ClaimTypes.Name`: User.Name
- Custom claim `GoogleId`: User.GoogleId (for future reference)

**Access in Controllers**:
```csharp
var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
var userEmail = User.FindFirstValue(ClaimTypes.Email);
```

---

## 4. Validation and Business Logic

### 4.1 Configuration-Driven Validation

#### 4.1.1 Configuration Schema
**Location**: `appsettings.json`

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
  }
}
```

#### 4.1.2 Configuration Validation Rules
**Validated at Startup** (using `IValidateOptions<BookingSettings>`):

| Setting | Rule | Error Message |
|---------|------|---------------|
| SlotLengthMinutes | Must be > 0 and <= 240 | "Slot length must be between 1 and 240 minutes" |
| WorkingHours.StartTime | Must be valid 24-hour time format | "Invalid start time format (use HH:mm)" |
| WorkingHours.EndTime | Must be valid 24-hour time format | "Invalid end time format (use HH:mm)" |
| WorkingHours | EndTime must be > StartTime | "End time must be after start time" |
| WorkingDays | Must contain at least 1 day | "At least one working day must be specified" |
| WorkingDays | Values must be valid day names | "Invalid day name in WorkingDays" |
| TimeDisplayFormat | Must be "12-hour" or "24-hour" | "TimeDisplayFormat must be '12-hour' or '24-hour'" |
| MaxWeeksInFuture | Must be between 1 and 52 | "MaxWeeksInFuture must be between 1 and 52 weeks" |

**Implementation**:
```csharp
public class BookingSettingsValidator : IValidateOptions<BookingSettings>
{
    public ValidateOptionsResult Validate(string name, BookingSettings options)
    {
        // Validation logic here
        if (options.SlotLengthMinutes <= 0 || options.SlotLengthMinutes > 240)
            return ValidateOptionsResult.Fail("Slot length must be between 1 and 240 minutes");

        // ... more validations

        return ValidateOptionsResult.Success;
    }
}
```

**Registration** (in `Program.cs`):
```csharp
services.AddOptions<BookingSettings>()
    .Bind(Configuration.GetSection("BookingSettings"))
    .ValidateOnStart();

services.AddSingleton<IValidateOptions<BookingSettings>, BookingSettingsValidator>();
```

### 4.2 Runtime Business Rule Validation

#### 4.2.1 Booking Creation Validation (in Order of Execution)

| Rule | Validation Logic | Error Message | HTTP Status |
|------|------------------|---------------|-------------|
| **Idempotency** | Check if IdempotencyKey exists in database | Return success with existing booking (not an error) | 200 OK |
| **Future Date** | `SlotDateTime > DateTime.UtcNow` | "Cannot book slots in the past or current time" | 400 Bad Request |
| **Booking Window** | `SlotDateTime <= DateTime.UtcNow.AddWeeks(MaxWeeksInFuture)` | "Cannot book slots beyond {X} weeks in the future" | 400 Bad Request |
| **Working Hours** | `SlotDateTime.Hour >= WorkingHoursStart AND SlotDateTime.Hour < WorkingHoursEnd` | "Slot is outside working hours ({start} - {end})" | 400 Bad Request |
| **Working Days** | `WorkingDays.Contains(SlotDateTime.DayOfWeek.ToString())` | "Slot is on a non-working day" | 400 Bad Request |
| **Slot Alignment** | `SlotDateTime.Minute % SlotLengthMinutes == 0` | "Invalid slot time (must align with {X}-minute intervals)" | 400 Bad Request |
| **One Per Day** | Query: `COUNT(*) WHERE UserId = @userId AND DATE(SlotDateTime) = DATE(@slotDateTime)` | "You already have a booking on this day" | 400 Bad Request |
| **Slot Availability** | Query: `EXISTS WHERE SlotDateTime = @slotDateTime` | "This slot is already taken" | 409 Conflict |

#### 4.2.2 Cancellation Validation

| Rule | Validation Logic | Error Message | HTTP Status |
|------|------------------|---------------|-------------|
| **Booking Exists** | Query booking by ID | "Booking not found" | 404 Not Found |
| **Ownership** | `Booking.UserId == CurrentUserId` | "You can only cancel your own bookings" | 403 Forbidden |
| **Future Booking** | `Booking.SlotDateTime > DateTime.UtcNow` | "Cannot cancel past bookings" | 400 Bad Request |

### 4.3 Database-Level Constraints

These constraints provide a final safety net and are enforced by the database:

| Constraint | Table | Columns | Purpose |
|------------|-------|---------|---------|
| **Unique** | Users | GoogleId | Prevent duplicate Google accounts |
| **Unique** | Bookings | SlotDateTime | Prevent double-booking of same slot |
| **Unique** | Bookings | IdempotencyKey | Prevent duplicate submissions |
| **Composite Unique** | Bookings | (UserId, DATE(SlotDateTime)) | Enforce one-booking-per-day rule |
| **Foreign Key** | Bookings | UserId → Users.Id | Ensure referential integrity |
| **Not Null** | Users | GoogleId, Email, Name, CreatedAt | Ensure required data present |
| **Not Null** | Bookings | UserId, SlotDateTime, IdempotencyKey | Ensure required data present |

**Error Translation**:
When a database constraint violation occurs, translate to user-friendly message:

```csharp
catch (DbUpdateException ex) when (ex.InnerException is SqliteException sqliteEx)
{
    if (sqliteEx.SqliteErrorCode == 19) // CONSTRAINT violation
    {
        if (sqliteEx.Message.Contains("SlotDateTime"))
            return BadRequest(new { success = false, message = "This slot is already taken" });

        if (sqliteEx.Message.Contains("IdempotencyKey"))
            return Conflict(new { success = false, message = "Duplicate booking request" });

        if (sqliteEx.Message.Contains("idx_unique_user_date"))
            return BadRequest(new { success = false, message = "You already have a booking on this day" });
    }
}
```

### 4.4 Concurrency Control

#### 4.4.1 Optimistic Locking
- **Mechanism**: EF Core `[Timestamp]` attribute on `Booking.RowVersion`
- **Use Case**: Prevents lost updates if two processes read and modify same booking
- **Implementation**: Automatic via EF Core; catch `DbUpdateConcurrencyException`

**Example Scenario**:
1. User A fetches booking #123 (RowVersion = 1)
2. User B fetches booking #123 (RowVersion = 1)
3. User A cancels booking #123 → RowVersion updated to 2
4. User B attempts to cancel booking #123 → Exception thrown (RowVersion mismatch)

**Handling**:
```csharp
catch (DbUpdateConcurrencyException)
{
    return Conflict(new { success = false, message = "This booking was already modified or deleted" });
}
```

#### 4.4.2 Idempotency
- **Mechanism**: Unique constraint on `Booking.IdempotencyKey` (GUID)
- **Use Case**: Prevents duplicate bookings from double-clicks, browser retries, network issues
- **Client Responsibility**: Generate GUID before each booking request
- **Server Behavior**: If IdempotencyKey exists, return success with existing BookingId (not an error)

**Client-Side Implementation**:
```javascript
function bookSlot(slotDateTime) {
    const idempotencyKey = generateUUID();

    fetch('/Calendar/Book', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ slotDateTime, idempotencyKey })
    });
}
```

### 4.5 Input Sanitization and XSS Prevention

#### 4.5.1 Automatic Protections
- **Razor Views**: Automatic HTML encoding for all `@Model.Property` expressions
- **EF Core**: Parameterized queries prevent SQL injection
- **JSON Responses**: `System.Text.Json` automatically escapes special characters

#### 4.5.2 Manual Validation
- **DateTime Parsing**: Use `DateTime.TryParse()` with strict format
- **GUID Validation**: Use `Guid.TryParse()` to ensure valid format
- **String Lengths**: Apply `[MaxLength]` attributes to User.Name, User.Email

**Example**:
```csharp
public class User
{
    [MaxLength(100)]
    public string Name { get; set; }

    [MaxLength(255)]
    public string Email { get; set; }
}
```

### 4.6 Error Response Standards

All error responses follow a consistent JSON structure:

```json
{
  "success": false,
  "message": "User-friendly error message",
  "errors": ["Optional array of detailed validation errors"]
}
```

**HTTP Status Code Mapping**:
- **200 OK**: Successful operation (including idempotent duplicates)
- **400 Bad Request**: Validation errors, business rule violations
- **401 Unauthorized**: Not authenticated (middleware redirects to login)
- **403 Forbidden**: Authenticated but not authorized (e.g., canceling another user's booking)
- **404 Not Found**: Resource not found (e.g., invalid booking ID)
- **409 Conflict**: Race condition or database constraint violation
- **500 Internal Server Error**: Unexpected errors (logged, generic message shown to user)

**Production Security**:
- Never expose stack traces in production
- Log detailed errors server-side with correlation ID
- Return generic "An error occurred" message with correlation ID for support

---

## 5. Summary and Implementation Checklist

### 5.1 Controllers Overview

| Controller | Actions | Authorization | Primary Responsibility |
|------------|---------|---------------|------------------------|
| AuthController | Login, GoogleResponse, Logout | Mixed (Login=None, Logout=Required) | Google OAuth flow, session management |
| CalendarController | Index, Book, Cancel | All Required | Calendar display, booking CRUD operations |
| HomeController | Index, Error | None | Landing page, error handling |

### 5.2 Implementation Priorities (for MVP Completion)

#### Phase 1: Extend PoC to MVP
1. **Week Navigation**:
   - Add `weekOffset` parameter to CalendarController.Index
   - Implement Previous/Next week buttons in view
   - Enforce 12-week future limit

2. **Configuration Integration**:
   - Move hardcoded values (slot length, working hours) to `appsettings.json`
   - Implement `BookingSettings` model and validator
   - Inject `IOptions<BookingSettings>` into CalendarController

3. **Idempotency**:
   - Add `IdempotencyKey` column to Bookings table (migration)
   - Update BookSlotRequest DTO to include IdempotencyKey
   - Implement idempotency check in Book action

4. **Enhanced Validation**:
   - Implement all business rules from section 4.2.1
   - Add working days validation
   - Add slot alignment validation

5. **User Activity Tracking**:
   - Add `CreatedAt` and `LastLoginAt` columns to Users table (migration)
   - Update GoogleResponse action to set LastLoginAt

#### Phase 2: Polish and Hardening
6. **Anti-CSRF Protection**:
   - Add `[ValidateAntiForgeryToken]` to POST actions
   - Include `@Html.AntiForgeryToken()` in forms

7. **Error Handling**:
   - Implement global exception handler middleware
   - Create custom error pages (400, 403, 404, 500)
   - Add structured logging with `ILogger<T>`

8. **UI/UX Enhancements**:
   - Disable clicked buttons to prevent double-clicks
   - Add loading spinners during AJAX requests
   - Implement toast notifications for success/error messages
   - Add "All times in UTC" indicator

9. **Responsive Design**:
   - Mobile-friendly calendar layout (optional for MVP)

10. **Testing**:
    - Unit tests for validation logic
    - Integration tests for booking scenarios
    - Manual testing with 2+ concurrent users

### 5.3 Out of Scope (Post-MVP)
- Admin panel and user management UI
- Email notifications
- Calendar export (iCal, Google Calendar integration)
- Booking history and analytics
- Multiple timezones
- Advanced scheduling (recurring bookings, group appointments)
- User account deletion via UI
- Real-time updates with SignalR

---

**Document Version**: 1.0
**Last Updated**: 2025-10-26
**Status**: Ready for Implementation
**Project**: SlotBook MVP
