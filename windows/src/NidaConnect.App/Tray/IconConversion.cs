using System.Drawing;
using System.Runtime.InteropServices;

namespace NidaConnect.App.Tray;

/// <summary>Turns a drawn bitmap into an icon that owns its own handle.</summary>
internal static class IconConversion
{
    public static Icon FromBitmap(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        var handle = bitmap.GetHicon();
        try
        {
            // Clone so the icon owns its own handle and the one from GetHicon can be released.
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint handle);
}
