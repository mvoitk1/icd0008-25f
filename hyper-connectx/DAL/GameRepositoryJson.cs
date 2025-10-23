using System.Text.Json;
using BLL;

namespace DAL;

public class GameRepositoryJson : IRepository<GameState>
{
    public List<string> List()
    {
        var dir = FileSystemHelpers.GetGameDirectory();
        return Directory.EnumerateFiles(dir, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();
    }

    public string Save(GameState data)
    {
        var dir = FileSystemHelpers.GetGameDirectory();
        var safeName = string.Join("_", data.Name.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        var fullPath = Path.Combine(dir, fileName);

        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(fullPath, json);
        return Path.GetFileNameWithoutExtension(fileName);
    }

    public GameState Load(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetGameDirectory(), id + ".json");
        if (!File.Exists(path))
            throw new FileNotFoundException($"Save file {id} not found!");

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GameState>(json)
               ?? throw new InvalidOperationException($"Save file {id} is invalid or empty!");
    }

    public void Delete(string id)
    {
        var path = Path.Combine(FileSystemHelpers.GetGameDirectory(), id + ".json");
        if (File.Exists(path)) File.Delete(path);
    }
}