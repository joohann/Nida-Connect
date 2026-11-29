using System.Drawing;
using System.Runtime.InteropServices;
using NidaConnect.App.Tray;
using NidaConnect.Core.Diagnostics;
using NidaConnect.Core.Labels;
using static NidaConnect.App.Interop.TaskbarInterop;

namespace NidaConnect.App.Label;

/// <summary>
/// The label in the taskbar itself, left of the notification icons, like the clock beside it and the macOS menu bar.
/// Windows 11 has no official place for text in the taskbar, so this is a small layered window of our own, created
/// owned by the taskbar and then made its child: a popup that has the taskbar as its parent from the start is
/// accepted, where turning a free window into its child is refused. When Windows still refuses, the label stays
/// away and the tray icon carries the figure instead (<see cref="IsInTaskbar"/>). A new taskbar, after Explorer
/// restarted, gets a new label.
/// </summary>
internal sealed class TaskbarLabel : ILabelView, IDisposable
{
    private const string ClassName = "NidaConnectTaskbarLabel";

    /// <summary>Tries per taskbar before giving up, once a second.</summary>
    private const int Tries = 4;

    /// <summary>Space between the label and the notification icons, in view pixels.</summary>
    private const int Gap = 4;

    private readonly ILog _log;
    private readonly WindowProc _proc;
    private nint _hwnd;
    private nint _taskbar;
    private int _failures;
    private bool _injected;
    private LabelState? _drawn;
    private (int X, int Y, int Width, int Height) _placed;
    private int _width;
    private int _height;

    public TaskbarLabel(ILog log)
    {
        _log = log;
        _proc = OnMessage;
        var windowClass = new WindowClass
        {
            Size = (uint)Marshal.SizeOf<WindowClass>(),
            Proc = _proc,
            Instance = GetModuleHandleW(null),
            ClassName = ClassName,
            Cursor = LoadCursorW(0, 32512),
        };
        RegisterClassExW(ref windowClass);
    }

    /// <summary>The label was clicked; the panel opens.</summary>
    public event Action? Clicked;

    /// <summary>True while the label sits in the taskbar; false when Windows refused it or the style hides it.</summary>
    public bool IsInTaskbar { get; private set; }

    public void Render(LabelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.ShowLabel)
        {
            Hide();
            return;
        }
        if (!EnsureWindow())
        {
            IsInTaskbar = false;
            return;
        }
        // Redraw when the label changed, or the taskbar's height did (another display scale).
        if (state != _drawn || (GetWindowRect(_taskbar, out var bar) && bar.Height != _height))
        {
            Draw(state);
        }
        Place();
        IsInTaskbar = true;
    }

    /// <summary>The taskbar has no room for the status; the tooltip and the panel show it.</summary>
    public void ShowStatus(string text)
    {
    }

    public void Dispose()
    {
        if (_hwnd != 0 && IsWindow(_hwnd))
        {
            DestroyWindow(_hwnd);
        }
        _hwnd = 0;
        _injected = false;
        _drawn = null;
        _placed = default;
        IsInTaskbar = false;
    }

    private void Hide()
    {
        if (_hwnd != 0 && IsWindow(_hwnd))
        {
            ShowWindow(_hwnd, SwHide);
        }
        _placed = default;
        IsInTaskbar = false;
    }

    private bool EnsureWindow()
    {
        var taskbar = FindWindowW("Shell_TrayWnd", null);
        if (taskbar == 0)
        {
            return false;
        }
        if (taskbar != _taskbar)
        {
            // A new taskbar, such as after Explorer restarted: start over.
            Dispose();
            _taskbar = taskbar;
            _failures = 0;
        }
        if (_injected && IsWindow(_hwnd) && GetParent(_hwnd) == taskbar)
        {
            return true;
        }
        if (_failures >= Tries)
        {
            return false;
        }
        if (_hwnd == 0 || !IsWindow(_hwnd))
        {
            _hwnd = CreateWindowExW(WsExLayered | WsExToolWindow | WsExNoActivate, ClassName, null,
                WsPopup, 0, 0, 0, 0, taskbar, 0, GetModuleHandleW(null), 0);
            if (_hwnd == 0)
            {
                Fail($"could not create ({Marshal.GetLastWin32Error()})");
                return false;
            }
        }
        if (SetParent(_hwnd, taskbar) == 0)
        {
            Fail($"the taskbar refused it ({Marshal.GetLastWin32Error()})");
            return false;
        }
        _injected = true;
        _drawn = null;
        _placed = default;
        _log.Info("label: in the taskbar");
        return true;
    }

    private void Fail(string reason)
    {
        _failures++;
        _log.Info($"label: {reason}, try {_failures} of {Tries}");
        if (_failures >= Tries)
        {
            _log.Info("label: the tray icon shows the figure instead");
        }
    }

    private void Draw(LabelState state)
    {
        GetWindowRect(_taskbar, out var bar);
        var scale = GetDpiForWindow(_hwnd) / 96f;
        using var bitmap = LabelArtist.Draw(state, scale, bar.Height, TaskbarTheme.IsLight());
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var hbitmap = bitmap.GetHbitmap(Color.FromArgb(0));
        var old = SelectObject(memory, hbitmap);
        try
        {
            var size = new Interop.TaskbarInterop.Size { Cx = bitmap.Width, Cy = bitmap.Height };
            var source = new Interop.TaskbarInterop.Point();
            var blend = new BlendFunction { BlendOp = AcSrcOver, SourceConstantAlpha = 255, AlphaFormat = AcSrcAlpha };
            if (!UpdateLayeredWindow(_hwnd, screen, 0, ref size, memory, ref source, 0, ref blend, UlwAlpha))
            {
                _log.Info($"label: drawing refused ({Marshal.GetLastWin32Error()})");
            }
            _width = bitmap.Width;
            _height = bitmap.Height;
            _drawn = state;
        }
        finally
        {
            SelectObject(memory, old);
            DeleteObject(hbitmap);
            DeleteDC(memory);
            _ = ReleaseDC(0, screen);
        }
    }

    /// <summary>
    /// Right-aligned against the notification icons, the full height of the taskbar, in the taskbar's own
    /// coordinates. Checked every second, so it follows icons that come and go; moved only when that changes.
    /// </summary>
    private void Place()
    {
        if (!GetWindowRect(_taskbar, out var bar))
        {
            return;
        }
        var notify = FindWindowExW(_taskbar, 0, "TrayNotifyWnd", null);
        var scale = GetDpiForWindow(_hwnd) / 96f;
        var right = notify != 0 && GetWindowRect(notify, out var icons) && icons.Width > 0
            ? icons.Left - bar.Left
            : bar.Width - (int)(320 * scale);
        var place = (X: right - _width - (int)Math.Round(Gap * scale), Y: 0, Width: _width, Height: _height);
        if (place == _placed)
        {
            return;
        }
        // On top of the taskbar's own content, which is a child window too.
        SetWindowPos(_hwnd, HwndTop, place.X, place.Y, place.Width, place.Height, SwpNoActivate | SwpShowWindow);
        _placed = place;
    }

    private nint OnMessage(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if (message is WmLButtonUp or WmRButtonUp)
        {
            Clicked?.Invoke();
            return 0;
        }
        return DefWindowProcW(hwnd, message, wParam, lParam);
    }
}
