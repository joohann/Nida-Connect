using H.NotifyIcon;
using NidaConnect.App.Common;
using NidaConnect.App.Label;
using NidaConnect.Core.Labels;
using DrawingColor = System.Drawing.Color;

namespace NidaConnect.App.Tray;

/// <summary>
/// Nida's icon in the notification area, in the label's colours: the taskbar's own colour, orange, red, or gold
/// at the adhan. It shows the mosque, or with the countdown and prayer time styles a short figure such as "47"
/// (Windows gives apps no room for text in the taskbar). The prayer and countdown are in its tooltip. A click opens
/// the panel. While Explorer restarts there is no taskbar and Windows refuses every change; those are skipped, and
/// once the new taskbar is there the icon and tooltip are sent again.
/// </summary>
internal sealed class TrayIconView : ILabelView, IDisposable
{
    private readonly TaskbarIcon _icon;
    private System.Drawing.Icon? _image;
    private LabelTone? _tone;
    private TrayFigure? _figure;
    private int _size;
    private string _text = string.Empty;
    private string _status = string.Empty;
    private bool _resend;

    public TrayIconView(string displayName, Action onClick)
    {
        var click = new ActionCommand(onClick);
        _icon = new TaskbarIcon
        {
            ToolTipText = displayName,
            NoLeftClickDelay = true,
            LeftClickCommand = click,
            RightClickCommand = click,
        };
        SetIcon(LabelTone.Normal, null);
        _icon.ForceCreate(false);
        // H.NotifyIcon adds the icon to the new taskbar itself; then send what it shows now.
        _icon.TrayIcon.MessageWindow.TaskbarCreated += (_, _) => _resend = true;
    }

    public void Render(LabelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var resend = _resend;
        _resend = false;
        if (resend || state.Tone != _tone || state.Figure != _figure || (state.Figure is not null && TrayIconSize.Pixels() != _size))
        {
            SetIcon(state.Tone, state.Figure);
        }
        if (resend || state.Text != _text)
        {
            _text = state.Text;
            UpdateToolTip();
        }
    }

    public void ShowStatus(string text)
    {
        _status = text;
        UpdateToolTip();
    }

    public void Dispose()
    {
        _icon.Dispose();
        _image?.Dispose();
    }

    private void UpdateToolTip()
    {
        try
        {
            _icon.TrayIcon.UpdateToolTip($"{_text}\n{_status}");
        }
        catch (InvalidOperationException)
        {
            // No taskbar at the moment, such as while Explorer restarts; sent again when it is back.
        }
    }

    private void SetIcon(LabelTone tone, TrayFigure? figure)
    {
        _tone = tone;
        _figure = figure;
        _size = TrayIconSize.Pixels();
        var previous = _image;
        _image = figure is null
            ? TrayLogoIcon.Create(Ink(tone), tone == LabelTone.Gold ? Convert(LabelPalette.Gold) : null)
            : TrayFigureIcon.Create(figure, Ink(tone), _size);
        try
        {
            _icon.UpdateIcon(_image);
        }
        catch (InvalidOperationException)
        {
            // No taskbar at the moment; sent again when it is back.
        }
        previous?.Dispose();
    }

    private static DrawingColor Ink(LabelTone tone) => tone switch
    {
        LabelTone.PreAdhan1 => Convert(LabelPalette.Orange),
        LabelTone.PreAdhan2 => Convert(LabelPalette.Red),
        LabelTone.Gold => Convert(LabelPalette.GoldInk),
        _ => TaskbarTheme.IsLight() ? DrawingColor.Black : DrawingColor.White,
    };

    private static DrawingColor Convert(Windows.UI.Color c) => DrawingColor.FromArgb(c.A, c.R, c.G, c.B);
}
