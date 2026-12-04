using System.Runtime.InteropServices;
using NidaConnect.Core.Diagnostics;

namespace NidaConnect.App.Updates;

/// <summary>
/// Gives WinSparkle's windows the Nida icon. WinSparkle sets its own gear icon from its DLL and offers no setting
/// for it, so this watches for windows of this process being shown and swaps the icon of its dialogs, in the title
/// bar and on the taskbar button.
/// </summary>
internal sealed class UpdateWindowIcon : IDisposable
{
    private const uint EventObjectShow = 0x8002;
    private const uint WinEventOutOfContext = 0;
    private const int ObjIdWindow = 0;
    private const uint WmSetIcon = 0x0080;
    private const int IconSmall = 0;
    private const int IconBig = 1;
    private const int SmCxIcon = 11;
    private const int SmCxSmIcon = 49;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x10;
    private const uint GaRoot = 2;
    private const uint SmtoAbortIfHung = 0x2;

    private readonly string _iconFile;
    private readonly ILog _log;
    private readonly WinEventProc _callback;
    private readonly Dictionary<int, nint> _icons = [];
    private nint _hook;

    private delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time);

    /// <summary>Starts watching. Call on a thread with a message loop (the UI thread): the events arrive there.</summary>
    public UpdateWindowIcon(string iconFile, ILog log)
    {
        _iconFile = iconFile;
        _log = log;
        _callback = OnShow;
        if (!File.Exists(iconFile))
        {
            return;
        }
        _hook = SetWinEventHook(EventObjectShow, EventObjectShow, 0, _callback, (uint)Environment.ProcessId, 0, WinEventOutOfContext);
        if (_hook == 0)
        {
            log.Info("updates: cannot watch for the update window, it keeps its own icon");
        }
    }

    private void OnShow(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (idObject != ObjIdWindow || hwnd == 0 || GetAncestor(hwnd, GaRoot) != hwnd || !IsUpdateWindow(hwnd))
        {
            return;
        }
        var dpi = (int)Math.Max(96u, GetDpiForWindow(hwnd));
        SetIcon(hwnd, IconSmall, GetSystemMetricsForDpi(SmCxSmIcon, (uint)dpi));
        SetIcon(hwnd, IconBig, GetSystemMetricsForDpi(SmCxIcon, (uint)dpi));
    }

    /// <summary>WinSparkle's windows are wxWidgets dialogs; the app's own windows are WinUI and have their icon.</summary>
    private static bool IsUpdateWindow(nint hwnd)
    {
        Span<char> name = stackalloc char[64];
        var length = GetClassName(hwnd, ref MemoryMarshal.GetReference(name), name.Length);
        var text = name[..Math.Max(0, length)];
        return text.SequenceEqual("#32770") || text.StartsWith("wx", StringComparison.Ordinal);
    }

    private void SetIcon(nint hwnd, int kind, int size)
    {
        if (!_icons.TryGetValue(size, out var icon))
        {
            icon = LoadImage(0, _iconFile, ImageIcon, size, size, LrLoadFromFile);
            if (icon == 0)
            {
                _log.Info($"updates: cannot load the {size} px icon");
                return;
            }
            _icons[size] = icon;
        }
        SendMessageTimeout(hwnd, WmSetIcon, kind, icon, SmtoAbortIfHung, 500, out _);
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            UnhookWinEvent(_hook);
            _hook = 0;
        }
        // The icons stay loaded: a window may still show them, and Windows frees them when the app ends.
    }

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint module, WinEventProc callback, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint hwnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hwnd, ref char name, int capacity);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern nint SendMessageTimeout(nint hwnd, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
}
