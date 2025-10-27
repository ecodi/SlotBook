# SlotBook Configuration Guide

## Overview

This guide provides instructions for system administrators on how to configure and manage SlotBook settings.

## Configuration Files

### appsettings.json

The main configuration file located at `SlotBook/appsettings.json`. This file contains all application settings.

**Important:** After making changes to this file, you must restart the application for changes to take effect.

## Configuration Sections

### 1. Booking Settings

Located under `BookingSettings` section:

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

#### SlotLengthMinutes
- **Description:** Duration of each booking slot in minutes
- **Constraints:** Must be between 1 and 240 minutes (4 hours)
- **Example Values:** 15, 30, 45, 60
- **Default:** 30

#### WorkingHours

##### StartTime
- **Description:** Start of working hours (when booking slots begin)
- **Format:** "HH:mm" in 24-hour format
- **Example Values:** "08:00", "09:00", "10:30"
- **Default:** "09:00"

##### EndTime
- **Description:** End of working hours (when booking slots stop)
- **Format:** "HH:mm" in 24-hour format
- **Constraint:** Must be after StartTime
- **Example Values:** "16:00", "17:00", "18:30"
- **Default:** "17:00"

#### WorkingDays
- **Description:** Days of the week when bookings are allowed
- **Format:** Array of day names (case-insensitive)
- **Valid Values:** "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
- **Constraint:** At least one day must be specified
- **Example:** `["Monday", "Wednesday", "Friday"]`
- **Default:** Monday through Friday

#### TimeDisplayFormat
- **Description:** How time is displayed in the calendar
- **Valid Values:** "12-hour" or "24-hour"
- **Example:**
  - "12-hour" displays as "2:30 PM"
  - "24-hour" displays as "14:30"
- **Default:** "24-hour"

#### MaxWeeksInFuture
- **Description:** How far in advance users can book slots
- **Constraints:** Must be between 1 and 52 weeks
- **Default:** 12
- **Note:** Users can view past weeks for booking history, but cannot book slots beyond this limit

### 2. Authentication Settings

Located under `Authentication` section:

```json
{
  "Authentication": {
    "Google": {
      "ClientId": "your-client-id.apps.googleusercontent.com",
      "ClientSecret": "your-client-secret"
    }
  }
}
```

#### Google OAuth Configuration

##### ClientId
- **Description:** Google OAuth 2.0 Client ID
- **How to Obtain:**
  1. Go to [Google Cloud Console](https://console.cloud.google.com/)
  2. Create a new project or select existing
  3. Enable Google+ API
  4. Create OAuth 2.0 credentials
  5. Add authorized redirect URIs: `https://yourdomain.com/signin-google`
- **Storage:** Use User Secrets for development, Environment Variables for production

##### ClientSecret
- **Description:** Google OAuth 2.0 Client Secret
- **Security:** NEVER commit this to source control
- **Storage:** Use User Secrets for development, Environment Variables for production

### 3. Database Configuration

Located under `ConnectionStrings` section:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=slotbook.db"
  }
}
```

#### DefaultConnection
- **Description:** SQLite database file path
- **Default:** "Data Source=slotbook.db" (creates file in application directory)
- **Note:** Database file is created automatically if it doesn't exist

## Configuration Validation

The application validates all configuration settings on startup. If validation fails, the application will not start and will display an error message indicating the problem.

### Common Validation Errors

1. **"Slot length must be between 1 and 240 minutes"**
   - Solution: Ensure `SlotLengthMinutes` is within valid range

2. **"End time must be after start time"**
   - Solution: Check that `WorkingHours.EndTime` is later than `WorkingHours.StartTime`

3. **"At least one working day must be specified"**
   - Solution: Ensure `WorkingDays` array is not empty

4. **"Invalid day name in WorkingDays"**
   - Solution: Check spelling of day names (must be full names like "Monday", not "Mon")

5. **"TimeDisplayFormat must be '12-hour' or '24-hour'"**
   - Solution: Use exact format strings as specified

6. **"MaxWeeksInFuture must be between 1 and 52 weeks"**
   - Solution: Set value within valid range

## Environment-Specific Configuration

### Development (appsettings.Development.json)

Create this file for development-specific overrides:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

### Production

For production deployment:

1. **Use Environment Variables** for sensitive data:
   ```bash
   export Authentication__Google__ClientId="your-client-id"
   export Authentication__Google__ClientSecret="your-client-secret"
   ```

2. **Create appsettings.Production.json** for production-specific settings:
   ```json
   {
     "Logging": {
       "LogLevel": {
         "Default": "Warning",
         "Microsoft.AspNetCore": "Warning"
       }
     }
   }
   ```

## User Secrets (Development Only)

For local development, store sensitive data using User Secrets:

```bash
cd SlotBook
dotnet user-secrets set "Authentication:Google:ClientId" "your-client-id"
dotnet user-secrets set "Authentication:Google:ClientSecret" "your-client-secret"
```

## Common Configuration Scenarios

### Scenario 1: Half-hour slots, 9-5 weekdays
```json
{
  "SlotLengthMinutes": 30,
  "WorkingHours": {
    "StartTime": "09:00",
    "EndTime": "17:00"
  },
  "WorkingDays": ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"]
}
```

### Scenario 2: Hour-long slots, 10-6 including Saturday
```json
{
  "SlotLengthMinutes": 60,
  "WorkingHours": {
    "StartTime": "10:00",
    "EndTime": "18:00"
  },
  "WorkingDays": ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"]
}
```

### Scenario 3: 15-minute slots, extended hours
```json
{
  "SlotLengthMinutes": 15,
  "WorkingHours": {
    "StartTime": "08:00",
    "EndTime": "20:00"
  },
  "WorkingDays": ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"]
}
```

## Applying Configuration Changes

1. **Edit the configuration file** (`appsettings.json` or environment variables)
2. **Validate your changes** against the constraints listed above
3. **Restart the application**
   - Development: Stop and restart using `dotnet run`
   - Production: Restart the application service/container
4. **Check application logs** to confirm successful startup and configuration load

## Troubleshooting

### Application Won't Start After Configuration Change

1. Check the error message in the console/logs
2. Verify JSON syntax is correct (no missing commas, brackets, quotes)
3. Ensure all values meet validation constraints
4. Revert to previous working configuration if needed

### Changes Don't Appear to Take Effect

1. Confirm you restarted the application
2. Check you edited the correct configuration file
3. Verify environment variables aren't overriding file settings
4. Clear browser cache and refresh

### Time Zones

- SlotBook operates exclusively in UTC
- All times in configuration and database are UTC
- Users see times in UTC (clearly labeled in the UI)
- If you need to accommodate a specific timezone, adjust `WorkingHours` accordingly
  - Example: For EST (UTC-5), set "09:00" to represent 9 AM EST = 14:00 UTC

## Backup and Recovery

### Configuration Backup

1. Keep a backup copy of working configuration files
2. Version control: Commit `appsettings.json` to git (without secrets)
3. Document any custom settings in your deployment notes

### Database Backup

1. Locate the SQLite database file (default: `slotbook.db`)
2. Copy the file to a backup location
3. Consider regular automated backups for production

## Security Considerations

1. **Never commit secrets** to source control
2. **Use HTTPS** in production (configured via hosting environment)
3. **Restrict file permissions** on configuration files in production
4. **Rotate Google OAuth credentials** periodically
5. **Monitor logs** for configuration-related errors or security issues

## Support

For configuration issues or questions:
- Review this documentation
- Check application logs for detailed error messages
- Consult the PRD and technical architecture documents
- Review the validation rules in `BookingSettingsValidator.cs`

---

**Version:** 1.0
**Last Updated:** January 2025
**Related Documents:** AGENTS.md, CLAUDE.md, .ai/prd.md
