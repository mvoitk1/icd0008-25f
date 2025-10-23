using System.Text.Json;
using BLL;

namespace DAL;

public class ConfigRepositoryJson : IRepository<GameConfiguration>
{
    public List<string> List()
    {
        var dir = FileSystemHelpers.GetConfigDirectory();
        return Directory.EnumerateFiles(dir, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();
    }

    public string Save(GameConfiguration data)
    {
        var dir = FileSystemHelpers.GetConfigDirectory();
        var safeName = string.Join("_", data.Name.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{safeName}_{data.BoardWidth}x{data.BoardHeight}_win{data.WinCondition}.json";
        var fullPath = Path.Combine(dir, fileName);
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(fullPath, json);
        return Path.GetFileNameWithoutExtension(fileName);
    }

    public GameConfiguration Load(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetConfigDirectory(), id + ".json");
        if (!File.Exists(path))
            throw new FileNotFoundException($"Config file {id} not found!");

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GameConfiguration>(json)
               ?? throw new InvalidOperationException($"Config file {id} is invalid or empty!");
    }

    public void Delete(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetConfigDirectory(), id + ".json");
        if (File.Exists(path)) File.Delete(path);
    }
}