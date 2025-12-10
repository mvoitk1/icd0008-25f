using System.Text.Json;
using BLL;

namespace DAL;

public class GameRepositoryJson : IRepository<GameState, GameSummary>
{
    public override List<(string id, GameSummary)> List()
    {
        var inProgressDir = FileSystemHelpers.GetInProgressGameDirectory();
        var finishedDir = FileSystemHelpers.GetFinishedGameDirectory();
        var summaries = new List<(string id, GameSummary)>();

        summaries.AddRange(ReadSummariesFromDir(inProgressDir, GameStatus.InProgress));
        summaries.AddRange(ReadSummariesFromDir(finishedDir, GameStatus.Finished));

        return summaries;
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
                state = JsonSerializer.Deserialize<GameState>(json);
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
        var dir = state.Status == GameStatus.Finished
            ? FileSystemHelpers.GetFinishedGameDirectory()
            : FileSystemHelpers.GetInProgressGameDirectory();

        var fileName = $"{state.Id}.json";
        var path = Path.Combine(dir, fileName);

        var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);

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
        return JsonSerializer.Deserialize<GameState>(json)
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
