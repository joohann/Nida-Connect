namespace NidaConnect.Core.Updates;

/// <summary>How a check for updates that the user asked for ended.</summary>
public enum UpdateCheckResult
{
    /// <summary>A newer version was found; the update window shows it.</summary>
    Available,

    /// <summary>This is the newest version.</summary>
    UpToDate,

    /// <summary>The feed could not be read or did not check out.</summary>
    Failed,

    /// <summary>Updates are off: no repository or key in config.json.</summary>
    Off,
}
