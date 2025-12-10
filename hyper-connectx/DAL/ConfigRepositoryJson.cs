using System.Text.Json;
using BLL;

namespace DAL;

public class ConfigRepositoryJson : IRepository<GameConfiguration, string>
{
    public override List<(string id, string)> List()
    {
        var dir = FileSystemHelpers.GetConfigDirectory();
        var result = new List<(string id, string)>();

        foreach (var fullFileName in Directory.EnumerateFiles(dir, "*.json"))
        {
            var fileName = Path.GetFileNameWithoutExtension(fullFileName);
            result.Add((fileName, fileName));
        }

        return result;
    }


    public override string Save(GameConfiguration data)
    {
        var json = JsonSerializer.Serialize(data);

        var safeName = string.Join("_", data.Name.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{safeName} - {data.BoardHeight}x{data.BoardWidth} - win: {data.WinCondition}" + ".json";
        var fullFileName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + fileName;
        
        File.WriteAllText(fullFileName, json);

        return fileName;
    }

    public override GameConfiguration Load(string id)
    {
        var jsonFilesName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + id + ".json";
        var jsonText = File.ReadAllText(jsonFilesName);
        var conf = JsonSerializer.Deserialize<GameConfiguration>(jsonText);

        return conf ?? throw new NullReferenceException($"Config file {jsonFilesName} doesn't exist");
    }

    public override void Delete(string id)
    {
        var jsonFilesName = FileSystemHelpers.GetConfigDirectory() + Path.DirectorySeparatorChar + id + ".json";
        if (File.Exists(jsonFilesName))
        {
            File.Delete(jsonFilesName);
        }
    }
}