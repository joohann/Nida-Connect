using System.Runtime.InteropServices;

namespace NidaConnect.App.Tray;

/// <summary>
/// The pixel size of a notification-area icon at the taskbar's display scale: 16 at 100%, 32 at 200%. The figure
/// is drawn at exactly this size, because text that Windows scales down turns soft.
/// </summary>
internal static class TrayIconSize
{
    private const int SmallIconWidth = 49; // SM_CXSMICON
    private const int Fallback = 32;

    public static int Pixels()
    {
        var taskbar = FindWindow("Shell_TrayWnd", null);
        var dpi = taskbar == 0 ? 0 : GetDpiForWindow(taskbar);
        if (dpi == 0)
        {
            return Fallback;
        }
        var size = GetSystemMetricsForDpi(SmallIconWidth, dpi);
        return size > 0 ? size : Fallback;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindow(string className, string? windowName);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);
}
