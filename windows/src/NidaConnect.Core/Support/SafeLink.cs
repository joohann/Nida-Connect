namespace NidaConnect.Core.Support;

/// <summary>Which links from the config may be opened in the browser: only absolute https links.</summary>
public static class SafeLink
{
    public static bool IsOpenable(Uri? uri) =>
        uri is { IsAbsoluteUri: true } && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);
}
