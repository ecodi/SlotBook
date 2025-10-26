# SlotBook - Proof of Concept Summary

## Overview
This document summarizes the minimal PoC implementation of SlotBook, a lightweight appointment booking system built with ASP.NET Core 9.0 MVC.

## Implementation Date
October 26, 2025

---

## Features Implemented

### ✅ Core Functionality

#### 1. Authentication
- **Google OAuth 2.0 Login**: Users authenticate exclusively via Google
- **Session Management**: Cookie-based authentication
- **User Creation**: Automatic user record creation on first login

#### 2. Weekly Calendar View
- **Current Week Display**: Shows Monday through Sunday
- **Time Slots**: 9:00 AM to 5:00 PM in 30-minute intervals (16 slots per day)
- **Color-Coded Slots**:
  - **White**: Available slots (future dates only)
  - **Green**: User's own bookings
  - **Gray**: Slots booked by other users
  - **Light Gray**: Past/current day slots (disabled)

#### 3. Booking System
- **One-Click Booking**: Click "Book" button on any available slot
- **Business Rules Enforced**:
  - Maximum 1 booking per user per day
  - No bookings allowed on current or past days
  - Optimistic locking prevents double-booking via database unique constraint
- **Immediate Feedback**: Success/error toast notifications

#### 4. Cancellation
- **One-Click Cancel**: Click "My Booking" button to cancel
- **Instant UI Update**: Slot becomes available immediately

### 🚫 Explicitly Excluded (Not in PoC)
- Week navigation (only current week shown)
- 12-week booking window enforcement
- Configuration files (hardcoded: 30-min slots, 9-5 hours)
- Working days validation (all 7 days shown)
- Idempotency keys
- CSRF protection
- Advanced error handling
- Multiple browser tab synchronization
- Network failure retry logic
- UTC timezone display
- Responsive mobile design
- Admin features

---

## Technology Stack

### Backend
- **Framework**: ASP.NET Core 9.0 MVC
- **Language**: C# 12
- **ORM**: Entity Framework Core 9.0
- **Database**: SQLite (file-based, zero configuration)
- **Authentication**: Google OAuth 2.0 via `Microsoft.AspNetCore.Authentication.Google`

### Frontend
- **View Engine**: Razor Views
- **CSS Framework**: Bootstrap 5
- **Icons**: Bootstrap Icons (CDN)
- **JavaScript**: Vanilla JavaScript with Fetch API

### Security
- Optimistic concurrency control using `[Timestamp]` attribute
- Unique database constraints for slot booking
- Parameterized queries via EF Core (SQL injection prevention)
- Automatic HTML encoding in Razor views (XSS prevention)

---

## Database Schema

### Users Table
| Column   | Type         | Constraints                |
|----------|--------------|----------------------------|
| Id       | INTEGER      | PRIMARY KEY, AUTOINCREMENT |
| GoogleId | TEXT         | NOT NULL, UNIQUE           |
| Email    | TEXT         | NOT NULL                   |
| Name     | TEXT         | NOT NULL                   |

### Bookings Table
| Column       | Type         | Constraints                      |
|--------------|--------------|----------------------------------|
| Id           | INTEGER      | PRIMARY KEY, AUTOINCREMENT       |
| UserId       | INTEGER      | FOREIGN KEY → Users.Id, NOT NULL |
| SlotDateTime | DATETIME     | NOT NULL, UNIQUE                 |
| RowVersion   | BLOB         | TIMESTAMP (optimistic locking)   |

**Key Constraints:**
- `SlotDateTime` has unique index (prevents double-booking at DB level)
- One-to-many relationship: User → Bookings (cascade delete)

---

## Project Structure

```
SlotBook/
├── Controllers/
│   ├── AuthController.cs          # Google OAuth login/logout
│   ├── CalendarController.cs      # Calendar view, Book/Cancel actions
│   └── HomeController.cs          # Landing page
├── Models/
│   ├── User.cs                    # User entity
│   ├── Booking.cs                 # Booking entity with RowVersion
│   ├── ApplicationDbContext.cs    # EF Core DbContext
│   └── ErrorViewModel.cs          # Error handling
├── Views/
│   ├── Calendar/
│   │   └── Index.cshtml           # Weekly calendar grid
│   ├── Home/
│   │   └── Index.cshtml           # Landing page
│   └── Shared/
│       └── _Layout.cshtml         # Main layout with nav
├── wwwroot/
│   ├── css/
│   │   └── calendar.css           # Calendar-specific styles
│   └── js/
│       └── calendar.js            # AJAX booking/cancellation
├── Migrations/
│   └── [timestamp]_InitialCreate.cs
├── appsettings.json               # App configuration
├── Program.cs                     # Startup configuration
└── SlotBook.csproj                # Project file with NuGet packages
```

---

## Setup Instructions

### Prerequisites
- **.NET 9.0 SDK** installed ([Download](https://dotnet.microsoft.com/download/dotnet/9.0))
- **Google Cloud Account** for OAuth credentials
- **Git** (optional, for version control)

### Step 1: Clone/Download Project
```bash
cd C:\Users\yod-p\RiderProjects\SlotBook
```

### Step 2: Install .NET EF Core Tools (if not installed)
```bash
dotnet tool install --global dotnet-ef --version 9.0.0
```

### Step 3: Restore NuGet Packages
```bash
cd SlotBook
dotnet restore
```

### Step 4: Configure Google OAuth 2.0

#### 4.1 Create Google OAuth Credentials
1. Go to [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project (or select existing)
3. Navigate to **APIs & Services → Credentials**
4. Click **+ CREATE CREDENTIALS → OAuth client ID**
5. Choose **Web application**
6. Configure:
   - **Name**: SlotBook PoC
   - **Authorized JavaScript origins**: `https://localhost:5001`
   - **Authorized redirect URIs**: `https://localhost:5001/signin-google`
7. Click **Create** and note the **Client ID** and **Client Secret**

#### 4.2 Store Credentials in User Secrets
```bash
cd SlotBook
dotnet user-secrets set "Authentication:Google:ClientId" "YOUR_CLIENT_ID_HERE"
dotnet user-secrets set "Authentication:Google:ClientSecret" "YOUR_CLIENT_SECRET_HERE"
```

**Example:**
```bash
dotnet user-secrets set "Authentication:Google:ClientId" "123456789-abc123xyz.apps.googleusercontent.com"
dotnet user-secrets set "Authentication:Google:ClientSecret" "GOCSPX-abcdefghijklmnop"
```

### Step 5: Verify Migration
```bash
dotnet ef migrations list
```
Expected output: `20251026162836_InitialCreate (Pending)`

### Step 6: Run the Application
```bash
dotnet run
```

Expected output:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:5001
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
```

### Step 7: Open in Browser
Navigate to: **https://localhost:5001**

**Note:** The database will be automatically created and migrated on first run (configured in `Program.cs`).

---

## Testing Guide

### Test Scenario 1: First User Flow
1. **Access Home Page**: Navigate to `https://localhost:5001`
2. **Login**: Click "Login with Google to Get Started"
3. **Authenticate**: Complete Google OAuth consent screen
4. **View Calendar**: Should redirect to weekly calendar view
5. **Book Slot**:
   - Find a future date (not today)
   - Click "Book" on any available slot
   - Observe: Slot turns green, toast shows "Slot booked successfully"
6. **Try Second Booking Same Day**:
   - Click "Book" on another slot on the same day
   - Observe: Error toast "You already have a booking on this day"
7. **Cancel Booking**:
   - Click "My Booking" button (green)
   - Observe: Slot becomes white/available, toast shows success
8. **Logout**: Click "Logout" in navigation

### Test Scenario 2: Multi-User Conflict
1. **User 1**: Login and book a slot (e.g., Tuesday 10:00 AM)
2. **User 2**: Open incognito/different browser, login with different Google account
3. **User 2 View**: Should see User 1's booking as gray "Taken"
4. **User 2 Attempt**: Try booking same slot → Should fail with "This slot is already taken"
5. **User 1 Cancel**: Cancel the booking
6. **User 2 Refresh**: Tuesday 10:00 AM should now be available

### Test Scenario 3: Past Date Validation
1. Login to calendar
2. **Observe**: All slots for today and past days are light gray with "-" text
3. **Verify**: No "Book" button appears on current/past day slots

---

## API Endpoints

### Authentication
- **GET** `/Auth/Login` - Initiates Google OAuth challenge
- **GET** `/Auth/GoogleResponse` - OAuth callback handler (creates/retrieves user)
- **GET** `/Auth/Logout` - Signs out user

### Calendar
- **GET** `/Calendar/Index` - Returns weekly calendar view (requires authentication)
- **POST** `/Calendar/Book` - Books a slot
  - **Request Body**: `{ "slotDateTime": "2025-10-28T10:00:00" }`
  - **Response**: `{ "success": true, "message": "...", "bookingId": 123 }`
- **POST** `/Calendar/Cancel` - Cancels a booking
  - **Request Body**: `{ "bookingId": 123 }`
  - **Response**: `{ "success": true, "message": "..." }`

---

## Configuration Details

### Hardcoded Constants (in `CalendarController.cs`)
```csharp
private const int SlotLengthMinutes = 30;     // 30-minute slots
private const int WorkingHoursStart = 9;      // 9 AM
private const int WorkingHoursEnd = 17;       // 5 PM (last slot at 4:30 PM)
```

### Database Connection (in `appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=slotbook.db"
  }
}
```
The `slotbook.db` file will be created in the `SlotBook/` directory on first run.

---

## Troubleshooting

### Issue: "Unable to configure HTTPS endpoint"
**Solution**: Trust the development certificate
```bash
dotnet dev-certs https --trust
```

### Issue: "Google authentication failed"
**Causes:**
1. Missing or incorrect Client ID/Secret in user secrets
2. Redirect URI mismatch in Google Console
3. Google+ API not enabled

**Solution:**
1. Verify secrets: `dotnet user-secrets list`
2. Check redirect URI: Must be exactly `https://localhost:5001/signin-google`
3. Enable Google+ API in Cloud Console

### Issue: "This slot is already taken" when booking empty slot
**Cause**: Database out of sync or previous failed transaction

**Solution**:
```bash
# Delete database and restart
cd SlotBook
rm slotbook.db
dotnet run
```

### Issue: Build warnings about null references
**Solution**: Already fixed with null-forgiving operator (`booking!.Id`)

---

## Performance Characteristics

### Expected Performance (PoC Scope)
- **Concurrent Users**: Up to 10
- **API Response Time**: < 2 seconds (95th percentile)
- **Calendar Load Time**: < 1 second
- **Button Click Feedback**: < 100ms (optimistic UI update)

### Database Performance
- **SQLite** is suitable for PoC with <10 users
- No indexes needed beyond unique constraints
- All queries use EF Core with eager loading (`.Include()`)

---

## Known Limitations (By Design)

1. **No Week Navigation**: Only current week visible
2. **Server Time**: All times are server-local (no timezone conversion)
3. **No Real-time Updates**: Manual refresh needed to see other users' bookings
4. **Basic Error Handling**: No retry logic or detailed error diagnostics
5. **No Audit Trail**: No logging of booking history or user actions
6. **Single Slot Type**: No support for different booking durations
7. **No Notifications**: No email confirmations or reminders

---

## Next Steps for Full MVP

To convert this PoC into a production-ready MVP:

1. **Week Navigation**: Add Previous/Next week buttons
2. **12-Week Window**: Enforce maximum booking horizon
3. **Configuration**: Move hardcoded values to `appsettings.json` with validation
4. **Working Days**: Implement weekday-only display (Mon-Fri)
5. **CSRF Protection**: Add anti-forgery tokens
6. **Idempotency**: Implement idempotency keys for double-submit prevention
7. **UTC Timezone**: Store all times in UTC, display in user timezone
8. **Responsive Design**: Mobile-friendly calendar layout
9. **Real-time Updates**: SignalR for live calendar updates
10. **Audit Logging**: Track all booking actions with timestamps
11. **Error Pages**: Friendly error pages with support info
12. **Integration Tests**: Automated testing for booking scenarios

---

## File Manifest

### Created Files (15)
| File | Purpose | LOC |
|------|---------|-----|
| `Models/User.cs` | User entity | 11 |
| `Models/Booking.cs` | Booking entity with concurrency | 17 |
| `Models/ApplicationDbContext.cs` | EF Core context | 42 |
| `Controllers/AuthController.cs` | Google OAuth flow | 71 |
| `Controllers/CalendarController.cs` | Calendar and booking logic | 171 |
| `Views/Calendar/Index.cshtml` | Weekly calendar UI | 83 |
| `wwwroot/js/calendar.js` | AJAX booking handlers | 128 |
| `wwwroot/css/calendar.css` | Calendar styling | 46 |
| `Migrations/[timestamp]_InitialCreate.cs` | Database schema | ~100 |

### Modified Files (5)
| File | Changes |
|------|---------|
| `SlotBook.csproj` | Added 3 NuGet packages, UserSecretsId |
| `Program.cs` | EF Core, Google OAuth, auto-migration |
| `appsettings.json` | Added connection string |
| `Views/Shared/_Layout.cshtml` | Auth UI, navigation, CSS references |
| `Views/Home/Index.cshtml` | Welcome page with login CTA |

**Total Lines of Code**: ~850 LOC

---

## Support & Maintenance

### Logs Location
- **Console Output**: Real-time logs during `dotnet run`
- **Structured Logging**: Configured via `appsettings.json` (default: Information level)

### Database Location
- **File**: `SlotBook/slotbook.db`
- **Backup**: Copy `slotbook.db` to backup location
- **Reset**: Delete file to start fresh (migrations auto-apply)

### Updating Code
After modifying models:
```bash
dotnet ef migrations add MigrationName
dotnet run  # Auto-applies pending migrations
```

---

## License & Credits

**Project**: SlotBook MVP PoC
**Created**: October 26, 2025
**Framework**: ASP.NET Core 9.0
**Database**: SQLite
**Authentication**: Google OAuth 2.0

---

## Appendix: User Secrets Reference

To view stored secrets:
```bash
cd SlotBook
dotnet user-secrets list
```

To remove secrets:
```bash
dotnet user-secrets remove "Authentication:Google:ClientId"
dotnet user-secrets remove "Authentication:Google:ClientSecret"
```

To clear all secrets:
```bash
dotnet user-secrets clear
```

---

**End of PoC Summary**
