using System.Text.Json;
using BLL;

namespace DAL;

public class GameRepositoryJson : IRepository<GameState, GameSummary>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // Ensure stable, human-readable JSON and consistent naming across apps
        WriteIndented = true,
        PropertyNamingPolicy = null,
        DictionaryKeyPolicy = null
    };
    public override List<(string id, GameSummary)> List()
    {
        var inProgressDir = FileSystemHelpers.GetInProgressGameDirectory();
        var finishedDir = FileSystemHelpers.GetFinishedGameDirectory();
        var summaries = new List<(string id, GameSummary)>();

        summaries.AddRange(ReadSummariesFromDir(inProgressDir, GameStatus.InProgress));
        summaries.AddRange(ReadSummariesFromDir(finishedDir, GameStatus.Finished));

        // Match EF behavior expectations: stable order (and a sensible default sort).
        // Web/Console can still apply their own filters, but the repository must be deterministic.
        return summaries
            .OrderByDescending(x => x.Item2.SavedAt)
            .ThenBy(x => x.id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private IEnumerable<(string id, GameSummary)> ReadSummariesFromDir(string dir, GameStatus status)
    {
        if (!Directory.Exists(dir)) yield break;

        foreach (var fullFileName in Directory.EnumerateFiles(dir, "*.json"))
        {
            GameState? state = null;

            try
            {
                var json = File.ReadAllText(fullFileName);
                state = JsonSerializer.Deserialize<GameState>(json, JsonOptions);
            }
            catch
            {
                // ignore corrupted or unreadable files
            }

            if (state == null) 
                continue;
            
            var id = Path.GetFileNameWithoutExtension(fullFileName);

            yield return (id , new GameSummary
            {
                Id = state.Id,
                Name = state.Name,
                Player1 = state.Player1Name,
                Player2 = state.Player2Name,
                Status = status,
                SavedAt = state.SavedAt
            });
        }
    }

    public override string Save(GameState state)
    {
        var fileName = $"{state.Id}.json";

        var inProgressPath = Path.Combine(FileSystemHelpers.GetInProgressGameDirectory(), fileName);
        var finishedPath = Path.Combine(FileSystemHelpers.GetFinishedGameDirectory(), fileName);

        // Decision must be based on the NEW state being saved (not on what was previously on disk).
        var destinationPath = state.Status == GameStatus.Finished
            ? finishedPath
            : inProgressPath;

        // Temporary debug log to validate correct routing between inprogress/ and finished/
        Console.WriteLine(
            $"[GameRepositoryJson.Save] status={state.Status} source(inprogress)={inProgressPath} destination={destinationPath}");

        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(destinationPath, json);

        // If a game became finished, ensure it no longer exists under inprogress/
        if (state.Status == GameStatus.Finished && File.Exists(inProgressPath))
        {
            File.Delete(inProgressPath);
        }

        return state.Id;
    }

    public override GameState Load(string id)
    {
        var file =
            Directory.GetFiles(FileSystemHelpers.GetInProgressGameDirectory(), $"{id}.json").FirstOrDefault() ??
            Directory.GetFiles(FileSystemHelpers.GetFinishedGameDirectory(), $"{id}.json").FirstOrDefault();

        if (file == null)
            throw new FileNotFoundException($"Mängu ID: {id} ei leitud!");

        var json = File.ReadAllText(file);
        return JsonSerializer.Deserialize<GameState>(json, JsonOptions)
               ?? throw new InvalidOperationException("Fail oli vigane!");
    }

    public override void Delete(string id)
    {
        foreach (var dir in new[]
                 {
                     FileSystemHelpers.GetInProgressGameDirectory(),
                     FileSystemHelpers.GetFinishedGameDirectory()
                 })
        {
            var path = Path.Combine(dir, id + ".json");
            if (File.Exists(path))
            {
                File.Delete(path);
                return;
            }
        }
    }
}
