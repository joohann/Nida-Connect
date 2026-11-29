using NidaConnect.Core.Configuration;

namespace NidaConnect.Core.Tests;

public class ConfigTests
{
    [Fact]
    public void Reads_the_central_config()
    {
        var config = new JsonConfigLoader(Path.Combine(AppContext.BaseDirectory, "config.json"),
            Path.Combine(AppContext.BaseDirectory, "platform.json")).Load();

        Assert.False(string.IsNullOrWhiteSpace(config.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(config.AppName));
        Assert.False(string.IsNullOrWhiteSpace(config.Version));
        Assert.Equal("https", config.Support.DonateUrl.Scheme);
        Assert.Equal("https", config.Support.ContactUrl.Scheme);
        Assert.EndsWith("/windows/appcast.xml", config.FeedUrl, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(config.ExecutableName));
        Assert.Equal("nida", config.HomeAssistant.IntegrationDomain);
        Assert.Equal(15, config.Away.DistanceKm);
        Assert.Equal("https", config.Standalone.SoundLibraryUrl.Scheme);
        Assert.Equal("https", config.Standalone.PlaceSearchUrl.Scheme);
    }

    [Fact]
    public void Refuses_a_key_in_both_files()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        File.WriteAllText(Path.Combine(folder, "shared.json"), """{ "appName": "A" }""");
        File.WriteAllText(Path.Combine(folder, "platform.json"), """{ "appName": "B" }""");

        Assert.Throws<InvalidDataException>(() =>
            new JsonConfigLoader(Path.Combine(folder, "shared.json"), Path.Combine(folder, "platform.json")).Load());
    }
}
