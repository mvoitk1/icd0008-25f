namespace BLL;

public class GameSummary
{
    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Player1 { get; set; } = default!;
    public string Player2 { get; set; } = default!;
    public GameStatus Status { get; set; }
    public DateTime SavedAt { get; set; }
}