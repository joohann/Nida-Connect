using NidaConnect.Core.Updates;
using Xunit;

namespace NidaConnect.Core.Tests;

public class ReleaseNotesTests
{
    private const string Appcast = """
        <html><head><meta charset="utf-8"><style>body{font-family:"Segoe UI"}h3{margin:0}</style></head><body><h3>Fixed</h3>
        <ul>
        <li><b>Dark title bars.</b> In dark mode the title bars of Settings &amp; Setup are dark too.</li>
        <li><b>Tidy &lt;window&gt;.</b> Only the notes.</li>
        </ul>
        </body></html>
        """;

    [Fact]
    public void ReadsHeadingsAndItemsWithBoldTitles()
    {
        var blocks = ReleaseNotes.Parse(Appcast);

        Assert.Equal(3, blocks.Count);
        Assert.Equal(NotesBlockKind.Heading, blocks[0].Kind);
        Assert.Equal("Fixed", blocks[0].Text);
        Assert.Equal(NotesBlockKind.Item, blocks[1].Kind);
        Assert.Equal([new NotesRun("Dark title bars.", true), new NotesRun(" In dark mode the title bars of Settings & Setup are dark too.", false)],
            blocks[1].Runs);
        Assert.Equal("Tidy <window>. Only the notes.", blocks[2].Text);
    }

    [Fact]
    public void LeavesOutTheStyleSheet()
    {
        Assert.DoesNotContain(ReleaseNotes.Parse(Appcast), b => b.Text.Contains("font-family", StringComparison.Ordinal));
    }

    [Fact]
    public void KeepsPlainTextAsOneParagraph()
    {
        var blocks = ReleaseNotes.Parse("Bug fixes and <i>small</i>   improvements.");

        Assert.Equal([new NotesBlock(NotesBlockKind.Paragraph, [new NotesRun("Bug fixes and small improvements.", false)])], blocks,
            new BlockComparer());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<html><body>  </body></html>")]
    public void GivesNothingForEmptyNotes(string? html)
    {
        Assert.Empty(ReleaseNotes.Parse(html));
    }

    private sealed class BlockComparer : IEqualityComparer<NotesBlock>
    {
        public bool Equals(NotesBlock? x, NotesBlock? y) => x?.Kind == y?.Kind && x!.Runs.SequenceEqual(y!.Runs);

        public int GetHashCode(NotesBlock obj) => obj.Kind.GetHashCode();
    }
}
