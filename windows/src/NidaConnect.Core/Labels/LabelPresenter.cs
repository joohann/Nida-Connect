using NidaConnect.Core.Domain;
using NidaConnect.Core.Localization;
using NidaConnect.Core.Prayers;
using NidaConnect.Core.Time;

namespace NidaConnect.Core.Labels;

/// <summary>
/// Turns the prayer day and the settings into what the label and tray icon show, such as "☾ Asr 47:09".
/// Normally in the taskbar's colour, orange during pre-adhan 1, red during pre-adhan 2, and at the adhan a
/// gold label with the prayer's name that pulses with the system seconds. Pure logic.
/// </summary>
public sealed class LabelPresenter(PrayerClock clock, TimeFormatter time, ILocalizer l, TrayFigureFormatter figures)
{
    public LabelState Present(LabelInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var settings = input.Settings;
        var colonVisible = ColonVisible(settings, input.Now);

        if (input.Signal is { } signal)
        {
            var name = l.T(signal.LocalizationKey());
            return new LabelState(true, name, new LabelLines(name), LabelTone.Gold, settings.ShowsMoon,
                HideColons: false, Dimmed: !colonVisible, Figure: null);
        }

        var next = clock.Upcoming(input.Day, input.PreAdhan, input.Now);
        var tone = settings.ColorPreAdhan ? Tone(next?.Phase ?? CountdownPhase.Normal) : LabelTone.Normal;
        var lines = Lines(next, settings, input.Now);
        var text = lines.Bottom is null ? lines.Top : $"{lines.Top} {lines.Bottom}";
        if (settings.Style == LabelStyle.Compact && next is not null)
        {
            // The tooltip names the prayer, also when the label leaves the name out.
            text = $"{l.T(next.Prayer.LocalizationKey())} {lines.Top}";
        }
        return new LabelState(settings.Style != LabelStyle.Icon, text, lines, tone, settings.ShowsMoon,
            HideColons: !colonVisible, Dimmed: false, Figure: figures.Figure(next, settings.Style, input.Now));
    }

    /// <summary>The colon shows on even seconds of the system clock and hides on odd ones, when blinking is on.</summary>
    public static bool ColonVisible(AppSettings settings, DateTimeOffset now) =>
        !settings.BlinkColon || Math.Floor(now.ToUnixTimeMilliseconds() / 1000.0) % 2 == 0;

    private LabelLines Lines(UpcomingPrayer? next, AppSettings settings, DateTimeOffset now)
    {
        if (next is null)
        {
            return new LabelLines(l.T("bar.noData"));
        }
        var value = settings.Style == LabelStyle.Time
            ? time.ShortTime(next.Time)
            : CountdownFormatter.Label(next.Remaining(now), settings.ShowSeconds,
                secondsAlways: settings.Style == LabelStyle.Precise);
        // Compact leaves out the name; the other styles put it over the value, like the clock's time over its date.
        return settings.Style == LabelStyle.Compact
            ? new LabelLines(value)
            : new LabelLines(l.T(next.Prayer.LocalizationKey()), value);
    }

    private static LabelTone Tone(CountdownPhase phase) => phase switch
    {
        CountdownPhase.PreAdhan1 => LabelTone.PreAdhan1,
        CountdownPhase.PreAdhan2 => LabelTone.PreAdhan2,
        _ => LabelTone.Normal,
    };
}
