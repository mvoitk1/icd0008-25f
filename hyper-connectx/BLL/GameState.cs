namespace BLL;

public class GameState
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "New Game";
    public DateTime SavedAt { get; set; } = DateTime.Now;

    public string Player1Name { get; set; } = "Player 1";
    public string Player2Name { get; set; } = "Player 2";
    public bool NextMoveByBlue { get; set; } = true;

    public int[][] Board { get; set; } = Array.Empty<int[]>();
    public int BoardWidth { get; set; }
    public int BoardHeight { get; set; }
    public int WinCondition { get; set; }
    public bool WrapAround { get; set; }

    public GameStatus Status { get; set; } = GameStatus.InProgress;

    public List<GameMove> Moves { get; set; } = new();
}

// See on väike abiklass ühe käigu jaoks
public class GameMove
{
    public int Column { get; set; }          // mis veergu mängiti
    public bool ByBlue { get; set; }         // kas sinine tegi käigu
}