using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using NidaConnect.Core.Labels;

namespace NidaConnect.App.Tray;

/// <summary>
/// Draws the tray figure, such as "47" or "15" over "42", in one colour at the icon's real pixel size. The text is
/// drawn as an outline scaled to fill the square, so two digits use the whole height and three still fit.
/// </summary>
internal static class TrayFigureIcon
{
    /// <summary>How much of the height one line of digits takes, and two stacked lines with the gap between.</summary>
    private const float SingleLine = 0.75f;
    private const float StackedLine = 0.46f;
    private const float StackGap = 0.07f;

    private static readonly Lazy<FontFamily> Family = new(() =>
    {
        foreach (var name in new[] { "Segoe UI Variable Display", "Segoe UI" })
        {
            try
            {
                return new FontFamily(name);
            }
            catch (ArgumentException)
            {
                // Not installed; try the next one.
            }
        }
        return FontFamily.GenericSansSerif;
    });

    public static Icon Create(TrayFigure figure, Color ink, int size)
    {
        ArgumentNullException.ThrowIfNull(figure);
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(ink);
            if (figure.Bottom is { } bottom)
            {
                var line = size * StackedLine;
                var top = (size - 2 * line - size * StackGap) / 2;
                Fill(g, brush, figure.Top, size, top, line);
                Fill(g, brush, bottom, size, top + line + size * StackGap, line);
            }
            else
            {
                var line = size * SingleLine;
                Fill(g, brush, figure.Top, size, (size - line) / 2, line);
            }
        }
        return IconConversion.FromBitmap(bitmap);
    }

    /// <summary>Fills the text centred in a band of the given height, as large as the band and the width allow.</summary>
    private static void Fill(Graphics g, Brush brush, string text, int size, float top, float height)
    {
        using var path = new GraphicsPath();
        path.AddString(text, Family.Value, (int)FontStyle.Bold, 100, PointF.Empty, StringFormat.GenericTypographic);
        var bounds = path.GetBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }
        var scale = Math.Min(height / bounds.Height, size / bounds.Width);
        var width = bounds.Width * scale;
        var drawnHeight = bounds.Height * scale;
        // Whole pixels for the baseline keep the digits sharp at 16 pixels.
        var x = (size - width) / 2;
        var y = MathF.Round(top + (height - drawnHeight) / 2);
        using var matrix = new Matrix();
        matrix.Translate(x, y);
        matrix.Scale(scale, scale);
        matrix.Translate(-bounds.X, -bounds.Y);
        path.Transform(matrix);
        g.FillPath(brush, path);
    }
}
