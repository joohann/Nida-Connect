using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using NidaConnect.Core.Labels;
using DrawingColor = System.Drawing.Color;

namespace NidaConnect.App.Label;

/// <summary>
/// Draws the label for the taskbar in the clock's style: the prayer's name over its time or countdown, centred, at
/// the clock's size. Plain text in the taskbar's colour, orange from the first pre-adhan and red from the second,
/// and at the adhan a gold rounded label with dark text that pulses with the seconds. Colons are left out on odd
/// seconds but keep their width, so nothing shifts.
/// </summary>
internal static class LabelArtist
{
    /// <summary>The taskbar clock's size: 9 points.</summary>
    private const float FontPoints = 9f;

    /// <summary>Room on each side of the text, and around it on the gold label, in view pixels.</summary>
    private const float Padding = 4f;
    private const float GoldPadding = 7f;

    /// <summary>The clock's font on Windows 11, or Segoe UI where it is missing. Looked up once.</summary>
    private static readonly Lazy<string> Family = new(() =>
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
    });

    /// <param name="height">The taskbar's height in pixels: the label fills it, so all of it can be clicked.</param>
    public static Bitmap Draw(LabelState state, float scale, int height, bool lightTaskbar)
    {
        ArgumentNullException.ThrowIfNull(state);
        var gold = state.Tone == LabelTone.Gold;
        using var font = new Font(Family.Value, FontPoints * scale * 96f / 72f,
            gold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;

        var lines = state.Lines.Bottom is { } bottom ? new[] { state.Lines.Top, bottom } : new[] { state.Lines.Top };
        var lineHeight = font.GetHeight() * 1.1f;
        var widths = lines.Select(line => Measure(line, font, format)).ToArray();
        var padding = (gold ? GoldPadding : Padding) * scale;
        var width = (int)Math.Ceiling(widths.Max() + 2 * padding);
        var textHeight = lineHeight * lines.Length;

        var bitmap = new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        // Almost transparent, but not quite: a fully transparent pixel would let clicks fall through.
        g.Clear(DrawingColor.FromArgb(1, 0, 0, 0));

        var alpha = state.Dimmed ? 140 : 255;
        var top = (height - textHeight) / 2;
        if (gold)
        {
            var tileHeight = textHeight + 2 * scale * 3;
            using var tile = Rounded(new RectangleF(0, (height - tileHeight) / 2, width, tileHeight), 5 * scale);
            using var fill = new SolidBrush(DrawingColor.FromArgb(alpha, Convert(LabelPalette.Gold)));
            g.FillPath(fill, tile);
        }
        var ink = state.Tone switch
        {
            LabelTone.Gold => Convert(LabelPalette.GoldInk),
            LabelTone.PreAdhan1 => Convert(LabelPalette.Orange),
            LabelTone.PreAdhan2 => Convert(LabelPalette.Red),
            _ => lightTaskbar ? DrawingColor.Black : DrawingColor.White,
        };
        using var brush = new SolidBrush(DrawingColor.FromArgb(alpha, ink));
        for (var i = 0; i < lines.Length; i++)
        {
            var x = (width - widths[i]) / 2;
            var y = top + i * lineHeight + (lineHeight - font.GetHeight()) / 2;
            foreach (var c in lines[i])
            {
                var s = c.ToString();
                if (!(c == ':' && state.HideColons))
                {
                    g.DrawString(s, font, brush, x, y, format);
                }
                x += Measure(s, font, format);
            }
        }
        return bitmap;
    }


    /// <summary>Measured character by character, as drawn, so the blinking colon keeps its place.</summary>
    private static float Measure(string text, Font font, StringFormat format)
    {
        using var probe = new Bitmap(1, 1);
        using var g = Graphics.FromImage(probe);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var total = 0f;
        foreach (var c in text)
        {
            total += g.MeasureString(c.ToString(), font, PointF.Empty, format).Width;
        }
        return total;
    }

    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static DrawingColor Convert(Windows.UI.Color c) => DrawingColor.FromArgb(c.A, c.R, c.G, c.B);
}
