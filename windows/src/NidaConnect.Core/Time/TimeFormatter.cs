using System.Globalization;

namespace NidaConnect.Core.Time;

/// <summary>Shows clock times in the user's regional format (Windows region settings), in the local time zone.</summary>
public sealed class TimeFormatter(LocalCalendar calendar, CultureInfo regionCulture)
{
    public string ShortTime(DateTimeOffset instant) => calendar.ToLocal(instant).ToString("t", regionCulture);

    /// <summary>
    /// The hour and the minutes apart, such as ("15", "42") or ("3", "42") on a 12-hour clock, for the stacked
    /// prayer time in the tray icon. The hour follows the region's short time pattern.
    /// </summary>
    public (string Hour, string Minute) ClockParts(DateTimeOffset instant)
    {
        var local = calendar.ToLocal(instant);
        var pattern = regionCulture.DateTimeFormat.ShortTimePattern;
        var twelveHour = !pattern.Contains('H', StringComparison.Ordinal);
        var padded = pattern.Contains(twelveHour ? "hh" : "HH", StringComparison.Ordinal);
        var hour = twelveHour ? (local.Hour + 11) % 12 + 1 : local.Hour;
        return (hour.ToString(padded ? "00" : "0", CultureInfo.InvariantCulture),
            local.Minute.ToString("00", CultureInfo.InvariantCulture));
    }
}
