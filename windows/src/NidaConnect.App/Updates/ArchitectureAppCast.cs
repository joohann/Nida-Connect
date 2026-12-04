using System.Runtime.InteropServices;
using System.Xml.Linq;
using NetSparkleUpdater;
using NetSparkleUpdater.AppCastHandlers;
using NetSparkleUpdater.Interfaces;

namespace NidaConnect.App.Updates;

/// <summary>
/// Reads the appcast like NetSparkle does, but picks the installer for this PC: each version has one enclosure per
/// processor (sparkle:os "windows-x64" and "windows-arm64"), where NetSparkle would always take the first one.
/// Also keeps the installer arguments (sparkle:installerArguments) of the chosen enclosure.
/// </summary>
internal sealed class ArchitectureAppCast(ILogger? logger) : IAppCastGenerator
{
    private readonly XMLAppCastGenerator _xml = new(logger);
    private static readonly XNamespace Sparkle = "http://www.andymatuschak.org/xml-namespaces/sparkle";
    private readonly Dictionary<string, string> _arguments = [];

    /// <summary>The sparkle:os value of the installers that run on this PC.</summary>
    public static string ThisPlatform => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "windows-arm64" : "windows-x64";

    /// <summary>The installer arguments for a download link, as the appcast gives them; empty when it has none.</summary>
    public string ArgumentsFor(string? downloadLink) =>
        downloadLink is not null && _arguments.TryGetValue(downloadLink, out var arguments) ? arguments : string.Empty;

    public AppCast DeserializeAppCast(string appCastString)
    {
        var appCast = _xml.DeserializeAppCast(appCastString);
        if (string.IsNullOrWhiteSpace(appCastString))
        {
            return appCast;
        }
        var items = XDocument.Parse(appCastString).Descendants("item").ToList();
        var kept = new List<AppCastItem>();
        foreach (var item in appCast.Items)
        {
            var element = items.FirstOrDefault(e => Version(e) == item.Version);
            var enclosure = element?.Elements("enclosure")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute(Sparkle + "os"), ThisPlatform, StringComparison.OrdinalIgnoreCase));
            if (enclosure is null)
            {
                continue;
            }
            item.OperatingSystem = ThisPlatform;
            item.DownloadLink = (string?)enclosure.Attribute("url") ?? string.Empty;
            item.DownloadSignature = (string?)enclosure.Attribute(Sparkle + "edSignature") ?? string.Empty;
            item.UpdateSize = long.TryParse((string?)enclosure.Attribute("length"), out var size) ? size : 0;
            _arguments[item.DownloadLink] = (string?)enclosure.Attribute(Sparkle + "installerArguments") ?? string.Empty;
            kept.Add(item);
        }
        appCast.Items.Clear();
        appCast.Items.AddRange(kept);
        return appCast;
    }

    public Task<AppCast> DeserializeAppCastAsync(string appCastString) => Task.Run(() => DeserializeAppCast(appCastString));

    public AppCast DeserializeAppCastFromFile(string filePath) => DeserializeAppCast(File.ReadAllText(filePath));

    public async Task<AppCast> DeserializeAppCastFromFileAsync(string filePath) =>
        DeserializeAppCast(await File.ReadAllTextAsync(filePath));

    // Writing appcasts is windows/scripts/release.sh's job; these just pass through.
    public string SerializeAppCast(AppCast appCast) => _xml.SerializeAppCast(appCast);

    public Task<string> SerializeAppCastAsync(AppCast appCast) => _xml.SerializeAppCastAsync(appCast);

    public void SerializeAppCastToFile(AppCast appCast, string outputPath) => _xml.SerializeAppCastToFile(appCast, outputPath);

    public Task SerializeAppCastToFileAsync(AppCast appCast, string outputPath) => _xml.SerializeAppCastToFileAsync(appCast, outputPath);

    private static string? Version(XElement item) =>
        (string?)item.Element(Sparkle + "version") ?? (string?)item.Element("enclosure")?.Attribute(Sparkle + "version");
}
