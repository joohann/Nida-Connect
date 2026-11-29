using NidaConnect.Core.Support;

namespace NidaConnect.Core.Tests;

public class SafeLinkTests
{
    [Theory]
    [InlineData("https://www.paypal.com/donate/?hosted_button_id=SGVVUM4GVYF66", true)]
    [InlineData("https://majikan.nl/contact-me", true)]
    [InlineData("http://majikan.nl/contact-me", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("file:///C:/Windows/notepad.exe", false)]
    [InlineData("mailto:someone@example.com", false)]
    public void Opens_only_absolute_https_links(string link, bool openable) =>
        Assert.Equal(openable, SafeLink.IsOpenable(new Uri(link, UriKind.RelativeOrAbsolute)));

    [Fact]
    public void Does_not_open_a_relative_or_missing_link()
    {
        Assert.False(SafeLink.IsOpenable(new Uri("/donate", UriKind.Relative)));
        Assert.False(SafeLink.IsOpenable(null));
    }
}
