# SlotBook Database Schema

## 1. Tables

### Users
Stores authenticated user information from Google OAuth.

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT | Unique user identifier |
| GoogleId | TEXT | NOT NULL, UNIQUE | Google OAuth unique identifier |
| Email | TEXT | NOT NULL | User's Google email address |
| Name | TEXT | NOT NULL | User's display name from Google |
| CreatedAt | DATETIME | NOT NULL, DEFAULT CURRENT_TIMESTAMP | Timestamp of first login |
| LastLoginAt | DATETIME | NULL | Timestamp of most recent login |

**Notes:**
- GoogleId serves as the external identity reference and must be unique
- CreatedAt is automatically set on user creation
- LastLoginAt is updated once per session to track user activity
- Email is stored for display purposes; not used for authentication

---

### Bookings
Manages appointment reservations with concurrency control and idempotency.

| Column | Data Type | Constraints | Description |
|--------|-----------|-------------|-------------|
| Id | INTEGER | PRIMARY KEY AUTOINCREMENT | Unique booking identifier |
| UserId | INTEGER | FOREIGN KEY → Users.Id, NOT NULL, ON DELETE CASCADE | Reference to user who made the booking |
| SlotDateTime | DATETIME | NOT NULL, UNIQUE | Exact date and time of the appointment slot (UTC) |
| RowVersion | BLOB | TIMESTAMP | Optimistic concurrency token (EF Core) |
| IdempotencyKey | TEXT | NOT NULL, UNIQUE | Client-generated GUID to prevent duplicate submissions |

**Notes:**
- SlotDateTime is stored in UTC timezone
- RowVersion is managed by EF Core for optimistic locking; triggers DbUpdateConcurrencyException on conflicts
- IdempotencyKey is generated client-side and sent with each booking request
- Cascade delete ensures bookings are removed when a user is deleted
- Hard delete pattern: no Status column, CanceledAt, or soft delete mechanism

---

## 2. Relationships

### User → Bookings (One-to-Many)
- **Cardinality**: One user can have multiple bookings (across different days)
- **Foreign Key**: Bookings.UserId → Users.Id
- **Delete Rule**: CASCADE (deleting a user removes all their bookings)
- **Business Rule**: Maximum 1 booking per user per day (enforced by composite unique index)

---

## 3. Indexes

### Primary Keys (Automatically Indexed)
- `Users.Id` (PRIMARY KEY)
- `Bookings.Id` (PRIMARY KEY)

### Unique Constraints
- `Users.GoogleId` (UNIQUE) - Prevents duplicate Google OAuth accounts
- `Bookings.SlotDateTime` (UNIQUE) - Prevents double-booking of the same slot by multiple users
- `Bookings.IdempotencyKey` (UNIQUE) - Prevents duplicate booking submissions

### Composite Unique Index
```sql
CREATE UNIQUE INDEX idx_unique_user_date
ON Bookings(UserId, DATE(SlotDateTime));
```
**Purpose**: Enforces the one-booking-per-day business rule at the database level. Prevents race conditions where a user might attempt to book multiple slots on the same day from different browser tabs or concurrent requests.

### Performance Indexes
```sql
CREATE INDEX idx_bookings_userid
ON Bookings(UserId);
```
**Purpose**: Optimizes queries that fetch all bookings for a specific user (e.g., displaying user's own bookings in the calendar).

```sql
CREATE INDEX idx_bookings_datetime
ON Bookings(SlotDateTime);
```
**Purpose**: Optimizes date-range queries for weekly calendar views (e.g., "SELECT all bookings WHERE SlotDateTime BETWEEN week_start AND week_end").

---

## 4. Constraints and Validation

### Database-Level Constraints

| Constraint Type | Table | Rule | Enforcement Level |
|-----------------|-------|------|-------------------|
| NOT NULL | Users | GoogleId, Email, Name, CreatedAt | Database |
| NOT NULL | Bookings | UserId, SlotDateTime, IdempotencyKey | Database |
| UNIQUE | Users | GoogleId | Database |
| UNIQUE | Bookings | SlotDateTime | Database |
| UNIQUE | Bookings | IdempotencyKey | Database |
| UNIQUE COMPOSITE | Bookings | (UserId, DATE(SlotDateTime)) | Database |
| FOREIGN KEY | Bookings | UserId → Users.Id | Database (SQLite foreign keys enabled) |

### Application-Level Validation

The following business rules are **NOT enforced at the database level** and must be validated in the application layer:

| Rule | Validation Logic |
|------|------------------|
| Slot within working hours | Check SlotDateTime time component against configured working hours (e.g., 9:00-17:00) |
| Slot on working days | Check SlotDateTime day of week against configured working days (e.g., Monday-Friday) |
| Booking window (12 weeks) | Check SlotDateTime is between tomorrow and 12 weeks from today |
| Future-only bookings | Check SlotDateTime > DateTime.UtcNow |
| Slot boundary alignment | Check SlotDateTime aligns with configured slot length (e.g., 30-minute intervals) |

**Rationale**: These rules depend on configuration parameters (stored in appsettings.json) that can change without database migrations, so validation is performed at the application level.

---

## 5. Concurrency Control

### Optimistic Locking (RowVersion)
- **Mechanism**: EF Core `[Timestamp]` attribute on Bookings.RowVersion
- **Behavior**:
  - RowVersion is automatically updated on every UPDATE operation
  - Concurrent modifications trigger `DbUpdateConcurrencyException`
  - Application catches exception and returns user-friendly error message
- **Use Case**: Prevents race condition where two users attempt to book the same slot simultaneously

### Idempotency (IdempotencyKey)
- **Mechanism**: Unique constraint on Bookings.IdempotencyKey
- **Behavior**:
  - Client generates GUID before making booking request
  - Duplicate requests with same IdempotencyKey fail with unique constraint violation
  - Application returns success for the first request and error for duplicates
- **Use Case**: Prevents duplicate bookings from double-clicks, network retries, or browser back-button scenarios

---

## 6. Design Decisions

### 1. Hard Delete for Bookings
**Decision**: Bookings are permanently deleted from the database when canceled (no soft delete).

**Rationale**:
- MVP scope does not require booking history or audit trail
- Simplifies data model (no Status, CanceledAt, or IsDeleted columns)
- Reduces database size and query complexity
- Future enhancement can add audit logging as a separate concerns

### 2. User Activity Timestamps
**Decision**: Added CreatedAt and LastLoginAt columns to Users table.

**Rationale**:
- CreatedAt: Tracks user registration date for analytics and debugging
- LastLoginAt: Helps identify active vs. inactive users, useful for future GDPR compliance (identifying accounts eligible for deactivation)
- Minimal storage overhead (<10 bytes per user)

### 3. Cascade Delete
**Decision**: Deleting a user cascades to delete all their bookings.

**Rationale**:
- User deletion is out of scope for MVP (FR-038)
- Ensures referential integrity if user deletion is manually performed via database tools
- Appropriate for MVP scale (up to 10 users); production system may require soft delete or archive strategy

### 4. Composite Unique Index for One-Booking-Per-Day
**Decision**: Enforce one-booking-per-day rule at database level with composite unique index.

**Rationale**:
- Prevents race conditions where application-level validation might fail under concurrent load
- Single source of truth for constraint enforcement
- SQLite supports partial indexes, but using DATE() function in index is more portable

### 5. UTC Timezone Storage
**Decision**: Store all SlotDateTime values in UTC.

**Rationale**:
- MVP operates in single timezone (FR-042)
- UTC storage ensures consistency and simplifies future timezone support
- Application layer handles display formatting (12-hour vs. 24-hour)

### 6. No Database-Level Time Validation
**Decision**: Do not use CHECK constraints or triggers for working hours, working days, or booking window validation.

**Rationale**:
- These rules depend on appsettings.json configuration that can change without database migrations
- SQLite has limited support for complex CHECK constraints with date/time functions
- Application-level validation provides better error messages and flexibility
- Database constraints would create tight coupling between schema and configuration

### 7. Idempotency Key as Text (GUID)
**Decision**: Store IdempotencyKey as TEXT type, not BLOB.

**Rationale**:
- SQLite has no native GUID type
- TEXT allows for readable GUID format (e.g., "123e4567-e89b-12d3-a456-426614174000")
- Simplifies debugging and manual database inspection
- Unique index on TEXT performs well for MVP scale

---

## 7. Migration Strategy

### Initial Migration
```bash
dotnet ef migrations add AddUserActivityAndIdempotency
dotnet ef database update
```

**Changes from PoC Schema:**
- Add Users.CreatedAt (NOT NULL, default CURRENT_TIMESTAMP)
- Add Users.LastLoginAt (NULL)
- Add Bookings.IdempotencyKey (NOT NULL, UNIQUE)
- Create idx_unique_user_date composite index
- Create idx_bookings_userid performance index
- Create idx_bookings_datetime performance index

**Backward Compatibility:**
- NOT NULL constraint on IdempotencyKey: Safe to add because Bookings table is empty in PoC
- CreatedAt default: Existing users (if any) will receive creation timestamp of migration execution

### Data Migration (if PoC users exist)
If the PoC database contains test users without CreatedAt/LastLoginAt:
```sql
-- Set CreatedAt to current time for existing users
UPDATE Users SET CreatedAt = CURRENT_TIMESTAMP WHERE CreatedAt IS NULL;

-- Leave LastLoginAt as NULL (will update on next login)
```

---

## 8. Entity Framework Core Configuration

### ApplicationDbContext.cs
```csharp
public class ApplicationDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Booking> Bookings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Users table
        modelBuilder.Entity<User>()
            .HasIndex(u => u.GoogleId)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(u => u.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // Bookings table
        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.SlotDateTime)
            .IsUnique();

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.IdempotencyKey)
            .IsUnique();

        modelBuilder.Entity<Booking>()
            .HasIndex(b => b.UserId);

        modelBuilder.Entity<Booking>()
            .Property(b => b.RowVersion)
            .IsRowVersion();

        // Composite unique index for one-booking-per-day rule
        modelBuilder.Entity<Booking>()
            .HasIndex(b => new { b.UserId, b.SlotDateTime })
            .IsUnique()
            .HasDatabaseName("idx_unique_user_date")
            .HasFilter("DATE(SlotDateTime)"); // SQLite-specific

        // Relationships
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
```

---

## 9. SQLite-Specific Considerations

### Foreign Key Support
**Requirement**: SQLite foreign keys must be explicitly enabled.

**Implementation** (in Program.cs):
```csharp
services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlite(connectionString, sqliteOptions =>
    {
        sqliteOptions.CommandTimeout(30);
    });
});

// Enable foreign keys in SQLite
using (var connection = new SqliteConnection(connectionString))
{
    connection.Open();
    using (var command = connection.CreateCommand())
    {
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
    }
}
```

### Date Function in Index
The composite unique index uses `DATE(SlotDateTime)` to extract the date portion for daily grouping. This is SQLite-specific syntax; migration to PostgreSQL/SQL Server will require index adjustment.

**PostgreSQL Equivalent**:
```sql
CREATE UNIQUE INDEX idx_unique_user_date
ON Bookings(UserId, CAST(SlotDateTime AS DATE));
```

**SQL Server Equivalent**:
```sql
CREATE UNIQUE INDEX idx_unique_user_date
ON Bookings(UserId, CAST(SlotDateTime AS DATE));
```

### GUID Storage
SQLite stores GUIDs as TEXT. EF Core handles conversion automatically when using `Guid` type in C# models.

**Example**:
```csharp
public class Booking
{
    public Guid IdempotencyKey { get; set; } // EF Core converts to TEXT in SQLite
}
```

### Timestamp/RowVersion
SQLite stores RowVersion as BLOB. EF Core's `[Timestamp]` attribute generates appropriate schema and handles concurrency checks.

---

## 10. Security Considerations

### SQL Injection Prevention
- **Mechanism**: All database access via EF Core with parameterized queries
- **No Risk**: No raw SQL queries or string concatenation in PoC/MVP

### Data Minimization
- **User Data**: Only GoogleId, Email, Name stored (no passwords, no sensitive PII)
- **Booking Data**: Only UserId and SlotDateTime (no personal notes or reasons)

### Authentication & Authorization
- **Authentication**: Google OAuth only (no local credentials)
- **Authorization**: Application-level checks ensure users can only cancel their own bookings
- **Session Management**: ASP.NET Core cookie authentication with secure, HttpOnly, SameSite=Strict attributes

---

## 11. Scalability and Performance

### MVP Capacity
- **Users**: Up to 10 concurrent users
- **Booking Window**: 12 weeks × 7 days × 16 slots = ~1,344 slots
- **Expected Bookings**: Maximum 10 users × 1 booking per day × 12 weeks = ~840 active bookings

### Query Patterns
| Query | Index Used | Expected Performance |
|-------|------------|----------------------|
| Fetch user's bookings | idx_bookings_userid | O(log n) + O(k) where k = bookings per user |
| Fetch week's bookings | idx_bookings_datetime | O(log n) + O(m) where m = bookings in range |
| Check slot availability | Bookings.SlotDateTime (UNIQUE) | O(log n) |
| Validate one-per-day | idx_unique_user_date | O(1) (constraint check) |

### Database File Size Estimate
- **Users**: 10 users × ~100 bytes = 1 KB
- **Bookings**: 840 bookings × ~150 bytes = 126 KB
- **Indexes**: ~50 KB
- **Total**: ~200 KB (negligible for SQLite performance)

### Migration Path
When scaling beyond 10 users:
1. **PostgreSQL/SQL Server**: EF Core migrations make this straightforward
2. **Add Caching**: Redis for frequently accessed data (weekly slot availability)
3. **Add Indexes**: Covering indexes for complex queries
4. **Partition Data**: Archive old bookings to separate table

---

## 12. Additional Notes

### Configuration vs. Database Storage
**Decision**: Slot length, working hours, and working days are stored in appsettings.json, NOT in the database.

**Rationale**:
- Simplifies MVP deployment (no admin UI needed to change settings)
- Configuration changes require application restart (acceptable for MVP per FR-031)
- Avoids complexity of database-driven configuration with validation

**Future Enhancement**: Introduce `SystemSettings` table for database-driven configuration with admin UI.

---

### Audit Trail (Future)
**Out of Scope for MVP**: No audit logging of booking actions.

**Future Schema Addition**:
```sql
CREATE TABLE AuditLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Action TEXT NOT NULL, -- 'BookingCreated', 'BookingCanceled'
    EntityType TEXT NOT NULL, -- 'Booking'
    EntityId INTEGER NOT NULL,
    Timestamp DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Details TEXT NULL -- JSON payload
);
```

---

### User Deactivation (Future)
**Out of Scope for MVP**: No user deactivation or account deletion (FR-038).

**Future Schema Modification**:
```sql
ALTER TABLE Users ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1; -- Boolean: 1=active, 0=deactivated
ALTER TABLE Users ADD COLUMN DeactivatedAt DATETIME NULL;
```

---

## 13. Validation Checklist

### Startup Validation
- [x] Users.GoogleId is unique
- [x] Bookings.SlotDateTime is unique
- [x] Bookings.IdempotencyKey is unique
- [x] Composite index enforces one-booking-per-day
- [x] Foreign key constraint on Bookings.UserId
- [x] RowVersion column configured for optimistic locking
- [x] SQLite foreign keys enabled

### Runtime Validation (Application Layer)
- [ ] SlotDateTime is in the future (> DateTime.UtcNow)
- [ ] SlotDateTime is within 12-week window
- [ ] SlotDateTime is within configured working hours
- [ ] SlotDateTime is on a configured working day
- [ ] SlotDateTime aligns with configured slot length
- [ ] User does not already have a booking on that date
- [ ] IdempotencyKey is a valid GUID

### Error Handling
- [ ] DbUpdateConcurrencyException → "This slot was just booked by another user"
- [ ] Unique constraint violation on SlotDateTime → "This slot is already taken"
- [ ] Unique constraint violation on IdempotencyKey → "Duplicate booking request (idempotency check failed)"
- [ ] Foreign key constraint violation → "Invalid user reference"

---

**Schema Version**: 1.0
**Last Updated**: 2025-10-26
**Project**: SlotBook MVP
**Database**: SQLite (file-based)
**ORM**: Entity Framework Core 9.0
