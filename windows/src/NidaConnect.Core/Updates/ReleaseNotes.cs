using System.Net;
using System.Text.RegularExpressions;

namespace NidaConnect.Core.Updates;

/// <summary>What a block of release notes is: a heading, an item of a list, or a plain paragraph.</summary>
public enum NotesBlockKind
{
    Heading,
    Item,
    Paragraph,
}

/// <summary>A piece of text in a block, bold or not.</summary>
public sealed record NotesRun(string Text, bool Bold);

/// <summary>One block of release notes, made of runs.</summary>
public sealed record NotesBlock(NotesBlockKind Kind, IReadOnlyList<NotesRun> Runs)
{
    public string Text => string.Concat(Runs.Select(r => r.Text));
}

/// <summary>
/// Reads the release notes of the appcast (the simple HTML that windows/scripts/release.sh writes: h3 headings,
/// list items and paragraphs with b for bold) into blocks the app shows with its own fonts and colours.
/// Other tags are dropped and their text kept, so unexpected notes still read as plain text.
/// </summary>
public static partial class ReleaseNotes
{
    public static IReadOnlyList<NotesBlock> Parse(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return [];
        }
        var body = BodyPattern().Match(html);
        var content = body.Success ? body.Groups[1].Value : html;
        content = HiddenPattern().Replace(content, string.Empty);
        var blocks = new List<NotesBlock>();
        foreach (Match match in BlockPattern().Matches(content))
        {
            var kind = match.Groups[1].Value.ToLowerInvariant() switch
            {
                "h1" or "h2" or "h3" or "h4" => NotesBlockKind.Heading,
                "li" => NotesBlockKind.Item,
                _ => NotesBlockKind.Paragraph,
            };
            var runs = Runs(match.Groups[2].Value);
            if (runs.Count > 0)
            {
                blocks.Add(new NotesBlock(kind, runs));
            }
        }
        if (blocks.Count == 0)
        {
            var runs = Runs(content);
            if (runs.Count > 0)
            {
                blocks.Add(new NotesBlock(NotesBlockKind.Paragraph, runs));
            }
        }
        return blocks;
    }

    private static List<NotesRun> Runs(string inner)
    {
        var runs = new List<NotesRun>();
        var bold = false;
        var position = 0;
        foreach (Match tag in TagPattern().Matches(inner))
        {
            Add(runs, inner[position..tag.Index], bold);
            var name = tag.Groups[2].Value.ToLowerInvariant();
            if (name is "b" or "strong")
            {
                bold = tag.Groups[1].Value != "/";
            }
            position = tag.Index + tag.Length;
        }
        Add(runs, inner[position..], bold);
        if (runs.Count > 0)
        {
            runs[0] = runs[0] with { Text = runs[0].Text.TrimStart() };
            runs[^1] = runs[^1] with { Text = runs[^1].Text.TrimEnd() };
            runs.RemoveAll(r => r.Text.Length == 0);
        }
        return runs;
    }

    private static void Add(List<NotesRun> runs, string raw, bool bold)
    {
        var text = SpacePattern().Replace(WebUtility.HtmlDecode(raw), " ");
        if (text.Length == 0)
        {
            return;
        }
        if (runs.Count > 0 && runs[^1].Bold == bold)
        {
            runs[^1] = runs[^1] with { Text = runs[^1].Text + text };
        }
        else
        {
            runs.Add(new NotesRun(text, bold));
        }
    }

    [GeneratedRegex(@"<body[^>]*>(.*)</body>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BodyPattern();

    [GeneratedRegex(@"<(style|script|head)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex HiddenPattern();

    [GeneratedRegex(@"<(h[1-4]|li|p)\b[^>]*>(.*?)</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex BlockPattern();

    [GeneratedRegex(@"<(/?)([a-zA-Z0-9]+)[^>]*>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacePattern();
}
