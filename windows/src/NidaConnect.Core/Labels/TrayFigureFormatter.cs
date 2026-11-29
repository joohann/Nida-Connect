using NidaConnect.Core.Domain;
using NidaConnect.Core.Localization;
using NidaConnect.Core.Time;

namespace NidaConnect.Core.Labels;

/// <summary>
/// Turns the next prayer into the figure in the tray icon. The countdown styles show the minutes left ("47"),
/// whole hours from one hour on ("2h"), and the seconds in the last minute. The prayer time style stacks the
/// hour over the minutes. The icon style shows no figure, only the mosque. Pure logic.
/// </summary>
public sealed class TrayFigureFormatter(TimeFormatter time, ILocalizer l)
{
    public TrayFigure? Figure(UpcomingPrayer? next, LabelStyle style, DateTimeOffset now)
    {
        if (next is null || style == LabelStyle.Icon)
        {
            return null;
        }
        if (style == LabelStyle.Time)
        {
            var (hour, minute) = time.ClockParts(next.Time);
            return new TrayFigure(hour, minute);
        }
        return new TrayFigure(Countdown(next.Remaining(now)));
    }

    private string Countdown(TimeSpan remaining)
    {
        var seconds = Math.Max(0, (long)Math.Ceiling(remaining.TotalSeconds));
        if (seconds < 60)
        {
            return seconds.ToString(l.Culture);
        }
        if (seconds < 3600)
        {
            // Rounded up, like the label, so it never shows 0 while time is left.
            return ((seconds + 59) / 60).ToString(l.Culture);
        }
        return l.T("tray.hours", seconds / 3600);
    }
}
