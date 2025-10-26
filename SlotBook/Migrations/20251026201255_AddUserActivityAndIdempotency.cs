using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SlotBook.Migrations
{
    /// <inheritdoc />
    public partial class AddUserActivityAndIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Users",
                type: "TEXT",
                nullable: true);

            // Set CreatedAt for existing users (if any) to current UTC timestamp
            migrationBuilder.Sql(
                "UPDATE Users SET CreatedAt = datetime('now') WHERE CreatedAt IS NULL");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginAt",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdempotencyKey",
                table: "Bookings",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_IdempotencyKey",
                table: "Bookings",
                column: "IdempotencyKey",
                unique: true);

            // Composite unique index for one-booking-per-day rule using DATE() function
            // This enforces that each user can only have one booking per calendar day
            migrationBuilder.Sql(
                @"CREATE UNIQUE INDEX idx_unique_user_date
                  ON Bookings(UserId, DATE(SlotDateTime))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_IdempotencyKey",
                table: "Bookings");

            migrationBuilder.Sql("DROP INDEX IF EXISTS idx_unique_user_date");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LastLoginAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "Bookings");
        }
    }
}
