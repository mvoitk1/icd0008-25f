namespace BLL;

public class GameSummary
{
    public GameSummary()
    {
    }

    public GameSummary(string id, string name, string player1, string player2, DateTime savedAt, GameStatus status)
    {
        Id = id;
        Name = name;
        Player1 = player1;
        Player2 = player2;
        SavedAt = savedAt;
        Status = status;
    }

    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Player1 { get; set; } = default!;
    public string Player2 { get; set; } = default!;
    public GameStatus Status { get; set; }
    public DateTime SavedAt { get; set; }
}