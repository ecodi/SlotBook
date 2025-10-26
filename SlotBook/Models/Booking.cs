using System.ComponentModel.DataAnnotations;

namespace SlotBook.Models;

public class Booking
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime SlotDateTime { get; set; }

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public required Guid IdempotencyKey { get; set; }

    // Navigation property
    public User User { get; set; } = null!;
}
