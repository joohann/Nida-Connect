using System.Text.Json;
using System.Text.Json.Nodes;

namespace NidaConnect.Core.Configuration;

/// <summary>
/// Reads the shared config.json of both apps (name, version, repository, support links) and the Windows part
/// (platform.json), which the build copies next to the executable, and joins them. A key may be in only one of them.
/// </summary>
public sealed class JsonConfigLoader(string sharedPath, string platformPath) : IConfigLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public AppConfig Load()
    {
        var shared = ReadObject(sharedPath);
        foreach (var (key, value) in ReadObject(platformPath).ToList())
        {
            if (shared.ContainsKey(key))
            {
                throw new InvalidDataException($"\"{key}\" is in both {sharedPath} and {platformPath}.");
            }
            shared[key] = value?.DeepClone();
        }
        return shared.Deserialize<AppConfig>(Options) ?? throw new InvalidDataException($"{sharedPath} is empty.");
    }

    private static JsonObject ReadObject(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonNode.Parse(stream) as JsonObject ?? throw new InvalidDataException($"{path} is not a JSON object.");
    }
}
