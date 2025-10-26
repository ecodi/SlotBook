namespace SlotBook.Models.ViewModels;

public enum SlotStatus
{
    Available,      // White, clickable
    MyBooking,      // Green, cancelable
    Taken,          // Gray, not clickable
    Disabled        // Light gray, past/current day
}
