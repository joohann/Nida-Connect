using System.Globalization;
using NidaConnect.Core.Time;

namespace NidaConnect.Core.Tests;

public class TimeFormatterTests
{
    [Theory]
    [InlineData("nl-NL", 15, "15")]
    [InlineData("nl-NL", 9, "09")]
    [InlineData("en-US", 15, "3")]
    [InlineData("en-US", 0, "12")]
    public void Clock_parts_follow_the_region_hour(string culture, int hour, string expected)
    {
        var formatter = new TimeFormatter(T.Calendar, CultureInfo.GetCultureInfo(culture));

        Assert.Equal((expected, "42"), formatter.ClockParts(T.At(hour, 42)));
    }
}
