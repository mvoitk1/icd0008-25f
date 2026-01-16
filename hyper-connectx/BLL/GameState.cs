namespace BLL;

public enum EGameMode
{
    Local = 0,
    RemoteLink = 1
}

public class GameState
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "New Game";
    public DateTime SavedAt { get; set; } = DateTime.Now;

    public string Player1Name { get; set; } = "Player 1";
    public string Player2Name { get; set; } = "Player 2";
    public bool NextMoveByBlue { get; set; } = true;

    // Player types must persist for HW05/HW06 (Human/AI), without requiring new migrations.
    public EPlayerType Player1Type { get; set; } = EPlayerType.Human;
    public EPlayerType Player2Type { get; set; } = EPlayerType.Human;

    /// <summary>
    /// Explicit gameplay mode for the game (local vs remote-link multiplayer).
    /// This must be persisted (EF + JSON) and must NOT be inferred at runtime.
    /// </summary>
    public EGameMode GameMode { get; set; } = EGameMode.Local;

    /// <summary>
    /// Optimistic concurrency token (EF: rowversion). WebApp echoes it back on POST.
    /// For EF this is Base64 of the <c>Games.Version</c> column.
    /// For JSON provider this may be null (no true rowversion).
    /// </summary>
    public string? ConcurrencyToken { get; set; }

    public int[][] Board { get; set; } = Array.Empty<int[]>();
    public int BoardWidth { get; set; }
    public int BoardHeight { get; set; }
    public int WinCondition { get; set; }
    public bool WrapAround { get; set; }

    public GameStatus Status { get; set; } = GameStatus.InProgress;

    public List<GameMove> Moves { get; set; } = new();

    // Configurations are immutable templates and must never be persisted from game saves.
    // Persist only the template id and re-hydrate configuration through a config repository on load.
    public string? ConfigurationId { get; set; }

    // Backward/forward guard: if any older/newer payload includes embedded configuration,
    // we must ignore it during (de)serialization to prevent accidental duplication/resaving.
    [System.Text.Json.Serialization.JsonIgnore]
    public GameConfiguration? Configuration { get; set; }
}

public class GameMove
{
    public int Column { get; set; }
    public bool ByBlue { get; set; }

    // Client generated id (GUID) for idempotent move submission (WebApp).
    public Guid ClientMoveId { get; set; }
}