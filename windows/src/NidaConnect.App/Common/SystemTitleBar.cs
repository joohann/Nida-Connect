using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace NidaConnect.App.Common;

/// <summary>Makes a window's title bar follow the light or dark app mode of Windows, as its content does.</summary>
internal static class SystemTitleBar
{
    public static void Apply(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.AppWindow.TitleBar.PreferredTheme = TitleBarTheme.UseDefaultAppMode;
    }
}
