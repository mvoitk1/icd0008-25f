using System.Text.Json;
using BLL;

namespace DAL;

public class ConfigRepositoryJson : IRepository<GameConfiguration, string>
{
    public List<string> List()
    {
        var dir = FileSystemHelpers.GetConfigDirectory();
        var result = new List<string>();

        foreach (var fullFileName in Directory.EnumerateFiles(dir))
        {
            var fileName = Path.GetFileName(fullFileName);
            if (!fileName.EndsWith(".json")) continue;
            result.Add(Path.GetFileNameWithoutExtension(fullFileName));
        }
        return result;
    }

    public string Save(GameConfiguration data)
    {
        var json = JsonSerializer.Serialize(data);

        var safeName = string.Join("_", data.Name.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{safeName} - {data.BoardHeight}x{data.BoardWidth} - win: {data.WinCondition}" + ".json";
        var fullFileName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + fileName;
        File.WriteAllText(fullFileName, json);

        return fileName;
    }

    public GameConfiguration Load(string id)
    {
        var jsonFilesName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + id + ".json";
        var jsonText = File.ReadAllText(jsonFilesName);
        var conf = JsonSerializer.Deserialize<GameConfiguration>(jsonText);

        return conf ?? throw new NullReferenceException($"Config file {jsonFilesName} doesn't exist");
    }

    public void Delete(string id)
    {
        var jsonFilesName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + id + ".json";
        if (File.Exists(jsonFilesName))
        {
            File.Delete(jsonFilesName);
        }
    }
}