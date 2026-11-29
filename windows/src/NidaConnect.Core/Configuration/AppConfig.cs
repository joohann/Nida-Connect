namespace NidaConnect.Core.Configuration;

/// <summary>
/// The central config: the shared config.json of both apps plus the Windows part. The product name lives only there.
/// <see cref="DisplayName"/> is what people see; <see cref="AppName"/> is the technical name for folders, the
/// installer and the registry, and must never change. Value object.
/// </summary>
public sealed record AppConfig(
    string DisplayName,
    string AppName,
    string ExecutableName,
    string AppId,
    string Version,
    string Repository,
    SupportConfig Support,
    HomeAssistantConfig HomeAssistant,
    AwayConfig Away,
    StandaloneConfig Standalone,
    UpdateConfig Update)
{
    /// <summary>Updates need a repository and a signing key; without them the app never trusts a feed.</summary>
    public bool UpdatesEnabled => !string.IsNullOrEmpty(Repository) && !string.IsNullOrEmpty(Update.PublicKey);

    /// <summary>The appcast address, with {repository} filled in.</summary>
    public string FeedUrl => Update.FeedUrl.Replace("{repository}", Repository, StringComparison.Ordinal);
}

public sealed record HomeAssistantConfig(string IntegrationDomain, double ReconnectSeconds, double MaxReconnectSeconds, int LoginPort);

/// <summary>Beyond <see cref="DistanceKm"/> from Nida's location the app uses its own times from Aladhan.</summary>
public sealed record AwayConfig(double DistanceKm, Uri AladhanUrl);

/// <summary>Without Home Assistant: the Nida sound library, and the place search for choosing a place by name.</summary>
public sealed record StandaloneConfig(Uri SoundLibraryUrl, Uri PlaceSearchUrl);

public sealed record UpdateConfig(string FeedUrl, string DownloadUrl, string ReleaseNotesUrl, string PublicKey, string KeyAccount, int CheckSeconds);

/// <summary>The donate and contact pages, opened in the browser from the settings.</summary>
public sealed record SupportConfig(Uri DonateUrl, Uri ContactUrl);
