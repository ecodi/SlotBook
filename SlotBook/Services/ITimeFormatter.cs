namespace SlotBook.Services;

public interface ITimeFormatter
{
    string Format(TimeSpan time);
}

public class TwelveHourTimeFormatter : ITimeFormatter
{
    public string Format(TimeSpan time)
    {
        var hour = time.Hours;
        var minute = time.Minutes;
        var period = hour >= 12 ? "PM" : "AM";
        hour = hour == 0 ? 12 : (hour > 12 ? hour - 12 : hour);
        return $"{hour}:{minute:D2} {period}";
    }
}

public class TwentyFourHourTimeFormatter : ITimeFormatter
{
    public string Format(TimeSpan time)
    {
        return $"{time.Hours:D2}:{time.Minutes:D2}";
    }
}
