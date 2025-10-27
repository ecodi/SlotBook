namespace SlotBook.IntegrationTests.Models;

public class BookingResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? BookingId { get; set; }
}

public class CancelResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class SlotStatusResponse
{
    public bool Success { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? BookingId { get; set; }
    public bool IsMyBooking { get; set; }
}
