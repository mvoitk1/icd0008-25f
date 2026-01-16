using System.Text.Json;
using BLL;

namespace DAL;

public class ConfigRepositoryJson : IRepository<GameConfiguration, string>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // Ensure stable, human-readable JSON and consistent naming across apps
        WriteIndented = true,
        PropertyNamingPolicy = null,
        DictionaryKeyPolicy = null
    };

    public override List<(string id, string)> List()
    {
        var dir = FileSystemHelpers.GetConfigDirectory();

        // Return deterministic order across platforms/backends.
        // IMPORTANT: UI must display configuration Name, never Id (EF navigation can mask this).
        return Directory.EnumerateFiles(dir, "*.json")
            .Select(fullFileName => Path.GetFileNameWithoutExtension(fullFileName))
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Select(id =>
            {
                try
                {
                    var path = Path.Combine(dir, id + ".json");
                    var jsonText = File.ReadAllText(path);
                    var conf = JsonSerializer.Deserialize<GameConfiguration>(jsonText, JsonOptions);

                    var name = conf?.Name?.Trim();
                    return (id, string.IsNullOrWhiteSpace(name) ? id : name);
                }
                catch
                {
                    // Be resilient: if a single config file is malformed, keep list usable.
                    return (id, id);
                }
            })
            .ToList();
    }

    public override string Save(GameConfiguration data)
    {
        // JSON mode uses the same ID format as EF mode: GUID string.
        // If the caller didn't provide an ID, generate one and keep the BLL model in sync.
        if (data.Id == Guid.Empty)
        {
            data.Id = Guid.NewGuid();
        }

        var json = JsonSerializer.Serialize(data, JsonOptions);

        var id = data.Id.ToString();
        var fileName = id + ".json";
        var fullFileName = Path.Combine(FileSystemHelpers.GetConfigDirectory(), fileName);

        File.WriteAllText(fullFileName, json);

        return id;
    }

    public override GameConfiguration Load(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetConfigDirectory(), id + ".json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Config with ID '{id}' not found.", path);
        }

        var jsonText = File.ReadAllText(path);
        var conf = JsonSerializer.Deserialize<GameConfiguration>(jsonText, JsonOptions)
                   ?? throw new InvalidOperationException($"Config file '{path}' is invalid.");

        // Defensive: ensure the ID matches the filename (single source of truth).
        if (conf.Id == Guid.Empty && Guid.TryParse(id, out var parsed))
        {
            conf.Id = parsed;
        }

        return conf;
    }

    public override void Delete(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetConfigDirectory(), id + ".json");
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}