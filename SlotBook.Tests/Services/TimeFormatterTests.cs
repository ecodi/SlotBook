using SlotBook.Services;

namespace SlotBook.Tests.Services;

public class TimeFormatterTests
{
    [Theory]
    [InlineData(9, 0, "9:00 AM")]
    [InlineData(9, 30, "9:30 AM")]
    [InlineData(12, 0, "12:00 PM")]
    [InlineData(12, 30, "12:30 PM")]
    [InlineData(13, 0, "1:00 PM")]
    [InlineData(16, 30, "4:30 PM")]
    [InlineData(0, 0, "12:00 AM")]
    [InlineData(0, 30, "12:30 AM")]
    public void TwelveHourTimeFormatter_FormatsCorrectly(int hour, int minute, string expected)
    {
        // Arrange
        var formatter = new TwelveHourTimeFormatter();
        var time = new TimeSpan(hour, minute, 0);

        // Act
        var result = formatter.Format(time);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(9, 0, "09:00")]
    [InlineData(9, 30, "09:30")]
    [InlineData(12, 0, "12:00")]
    [InlineData(13, 0, "13:00")]
    [InlineData(16, 30, "16:30")]
    [InlineData(0, 0, "00:00")]
    [InlineData(23, 59, "23:59")]
    public void TwentyFourHourTimeFormatter_FormatsCorrectly(int hour, int minute, string expected)
    {
        // Arrange
        var formatter = new TwentyFourHourTimeFormatter();
        var time = new TimeSpan(hour, minute, 0);

        // Act
        var result = formatter.Format(time);

        // Assert
        Assert.Equal(expected, result);
    }
}
