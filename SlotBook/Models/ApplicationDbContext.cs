using Microsoft.EntityFrameworkCore;

namespace SlotBook.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.GoogleId).IsUnique();
            entity.Property(e => e.GoogleId).IsRequired();
            entity.Property(e => e.Email).IsRequired();
            entity.Property(e => e.Name).IsRequired();
            // CreatedAt: SQLite limitation - cannot add NOT NULL with CURRENT_TIMESTAMP default
            // Column is nullable at DB level, but required in application model
            entity.Property(e => e.CreatedAt)
                .IsRequired(false); // Allow NULL at DB level for migration compatibility
            entity.Property(e => e.LastLoginAt).IsRequired(false);
        });

        // Booking configuration
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.Id);

            // Unique constraint: one booking per slot (prevents double-booking)
            entity.HasIndex(e => e.SlotDateTime).IsUnique();

            // Unique constraint: idempotency key (prevents duplicate submissions)
            entity.HasIndex(e => e.IdempotencyKey).IsUnique();

            // Performance index: fetch bookings by user
            entity.HasIndex(e => e.UserId);

            // Composite unique index: one booking per user per day
            // Note: SQLite doesn't support computed columns in indexes directly
            // This will need manual SQL in migration for DATE(SlotDateTime) function
            entity.HasIndex(e => new { e.UserId, e.SlotDateTime })
                .HasDatabaseName("ix_bookings_user_date");

            entity.Property(e => e.SlotDateTime).IsRequired();
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.Property(e => e.IdempotencyKey).IsRequired();

            // Relationship: User -> Bookings (one-to-many)
            entity.HasOne(e => e.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
