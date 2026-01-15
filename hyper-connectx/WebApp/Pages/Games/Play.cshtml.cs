using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class PlayModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;
    private readonly IRepository<GameConfiguration, string> _configRepo;

    public PlayModel(IRepository<GameState, GameSummary> gameRepo, IRepository<GameConfiguration, string> configRepo)
    {
        _gameRepo = gameRepo;
        _configRepo = configRepo;
    }

    [BindProperty(SupportsGet = true)]
    public string GameId { get; set; } = default!;

    public GameState State { get; private set; } = default!;

    public GameBrain Brain { get; private set; } = default!;

    // View-model helpers (no game logic changes)
    public bool IsFinished => State.Status != GameStatus.InProgress;

    public NewModel.InputModel PlayAgainInput { get; private set; } = new();

    [TempData]
    public string? Message { get; set; }

    public IActionResult OnGet()
    {
        if (string.IsNullOrWhiteSpace(GameId))
        {
            return RedirectToPage("/Games/Resume");
        }

        State = _gameRepo.Load(GameId);

        // Ensure board exists (EF provider projects it; JSON may have it persisted, but normalize just in case).
        State.Board = ProjectBoard(State.BoardWidth, State.BoardHeight, State.Moves);

        Brain = new GameBrain(State);

        // Prefill "Play again" form for /Games/New (same handler), using current game's configuration + player types.
        // NOTE: /Games/New OnPost will re-load configuration by id and create a new GameState; we just prefill its input.
        PlayAgainInput = new NewModel.InputModel
        {
            Name = $"{State.Name} (rematch)",
            ConfigurationId = State.ConfigurationId,
            Player1Name = State.Player1Name,
            Player2Name = State.Player2Name,
            Player1Type = State.Player1Type,
            Player2Type = State.Player2Type,
            WrapAround = State.WrapAround
        };

        return Page();
    }

    public IActionResult OnPostMove(string gameId, int column, int expectedMoveCount, string? concurrencyToken)
    {
        GameId = gameId;

        Console.WriteLine("=== Play.OnPostMove DEBUG ===");
        Console.WriteLine($"gameId={gameId} column={column} expectedMoveCount={expectedMoveCount}");
        Console.WriteLine($"posted concurrencyToken: {(concurrencyToken == null ? "NULL" : "len=" + concurrencyToken.Length)}");
        if (concurrencyToken != null)
        {
            Console.WriteLine($"posted concurrencyToken.IsNullOrWhiteSpace={string.IsNullOrWhiteSpace(concurrencyToken)}");
        }

        var loaded = _gameRepo.Load(gameId);
        Console.WriteLine($"loaded.Moves.Count={loaded.Moves.Count}");
        Console.WriteLine($"loaded.ConcurrencyToken: {(loaded.ConcurrencyToken == null ? "NULL" : "len=" + loaded.ConcurrencyToken.Length)}");

        if (expectedMoveCount != loaded.Moves.Count)
        {
            Message = "Game changed (or duplicate submit). Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        if (!string.IsNullOrWhiteSpace(concurrencyToken) &&
            !string.Equals(concurrencyToken, loaded.ConcurrencyToken, StringComparison.Ordinal))
        {
            Message = "Game changed. Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        if (loaded.Status != GameStatus.InProgress)
        {
            Message = "Game is finished. No more moves allowed.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        if (column < 0 || column >= loaded.BoardWidth)
        {
            Message = "Invalid column.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        loaded.Board = ProjectBoard(loaded.BoardWidth, loaded.BoardHeight, loaded.Moves);
        var brain = new GameBrain(loaded);

        // Human move is only allowed when current player is human
        if (brain.IsCurrentPlayerAI())
        {
            Message = "It is AI's turn.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        var ok = brain.MakeMove(column);
        if (!ok)
        {
            Message = "Column is full.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        loaded.Moves.Add(new GameMove { Column = column, ByBlue = !brain.NextMoveByBlue }); // After MakeMove toggles

        ApplyDerivedFieldsFromBrain(loaded, brain);

        // Optional single AI step after human move (H2AI)
        if (loaded.Status == GameStatus.InProgress && brain.IsCurrentPlayerAI())
        {
            var aiColumn = brain.GetAIMove();
            if (aiColumn >= 0 && aiColumn < loaded.BoardWidth && brain.MakeMove(aiColumn))
            {
                loaded.Moves.Add(new GameMove { Column = aiColumn, ByBlue = !brain.NextMoveByBlue });
                ApplyDerivedFieldsFromBrain(loaded, brain);
            }
        }

        // IMPORTANT:
        // `loaded` already contains the latest concurrency token from persistence.
        // Do NOT overwrite it with the posted token (which may be null/stale) before saving,
        // otherwise EF optimistic concurrency can fail immediately.
        try
        {
            _gameRepo.Save(loaded);
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine("=== InvalidOperationException CAUGHT in Play.OnPostMove (mapped to UI message) ===");
            Console.WriteLine($"Exception type: {ex.GetType().FullName}");
            Console.WriteLine($"Message: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner type: {ex.InnerException.GetType().FullName}");
                Console.WriteLine($"Inner message: {ex.InnerException.Message}");
            }

            Message = "Concurrency conflict. Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        return RedirectToPage("/Games/Play", new { gameId });
    }

    public IActionResult OnPostAIMove(string gameId, int expectedMoveCount, string? concurrencyToken)
    {
        GameId = gameId;

        Console.WriteLine("=== Play.OnPostAIMove DEBUG ===");
        Console.WriteLine($"gameId={gameId} expectedMoveCount={expectedMoveCount}");
        Console.WriteLine($"posted concurrencyToken: {(concurrencyToken == null ? "NULL" : "len=" + concurrencyToken.Length)}");
        if (concurrencyToken != null)
        {
            Console.WriteLine($"posted concurrencyToken.IsNullOrWhiteSpace={string.IsNullOrWhiteSpace(concurrencyToken)}");
        }

        var loaded = _gameRepo.Load(gameId);
        Console.WriteLine($"loaded.Moves.Count={loaded.Moves.Count}");
        Console.WriteLine($"loaded.ConcurrencyToken: {(loaded.ConcurrencyToken == null ? "NULL" : "len=" + loaded.ConcurrencyToken.Length)}");

        if (expectedMoveCount != loaded.Moves.Count)
        {
            Message = "Game changed (or duplicate submit). Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        if (!string.IsNullOrWhiteSpace(concurrencyToken) &&
            !string.Equals(concurrencyToken, loaded.ConcurrencyToken, StringComparison.Ordinal))
        {
            Message = "Game changed. Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        if (loaded.Status != GameStatus.InProgress)
        {
            Message = "Game is finished.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        loaded.Board = ProjectBoard(loaded.BoardWidth, loaded.BoardHeight, loaded.Moves);
        var brain = new GameBrain(loaded);

        if (!brain.IsCurrentPlayerAI())
        {
            Message = "It is a human turn.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        var aiColumn = brain.GetAIMove();
        if (aiColumn < 0 || aiColumn >= loaded.BoardWidth || !brain.MakeMove(aiColumn))
        {
            Message = "AI could not make a move.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        loaded.Moves.Add(new GameMove { Column = aiColumn, ByBlue = !brain.NextMoveByBlue });

        ApplyDerivedFieldsFromBrain(loaded, brain);

        // Same reasoning as in OnPostMove: keep the loaded concurrency token.
        try
        {
            _gameRepo.Save(loaded);
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine("=== InvalidOperationException CAUGHT in Play.OnPostAIMove (mapped to UI message) ===");
            Console.WriteLine($"Exception type: {ex.GetType().FullName}");
            Console.WriteLine($"Message: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner type: {ex.InnerException.GetType().FullName}");
                Console.WriteLine($"Inner message: {ex.InnerException.Message}");
            }

            Message = "Concurrency conflict. Please reload and try again.";
            return RedirectToPage("/Games/Play", new { gameId });
        }

        return RedirectToPage("/Games/Play", new { gameId });
    }

    private static void ApplyDerivedFieldsFromBrain(GameState state, GameBrain brain)
    {
        state.NextMoveByBlue = brain.NextMoveByBlue;

        // Update board projection
        state.Board = ProjectBoard(state.BoardWidth, state.BoardHeight, state.Moves);

        var win = brain.CheckWin();
        if (win != null)
        {
            state.Status = GameStatus.Finished;
            return;
        }

        if (brain.IsBoardFull())
        {
            state.Status = GameStatus.Finished;
        }
        else
        {
            state.Status = GameStatus.InProgress;
        }

        state.SavedAt = DateTime.UtcNow;
    }

    private static int[][] ProjectBoard(int width, int height, IReadOnlyList<GameMove> moves)
    {
        var board = new int[height][];
        for (int y = 0; y < height; y++)
        {
            board[y] = new int[width];
        }

        foreach (var move in moves)
        {
            var col = move.Column;
            if (col < 0 || col >= width) continue;

            var piece = move.ByBlue ? 1 : 2;

            for (int row = 0; row < height; row++)
            {
                if (board[row][col] == 0)
                {
                    board[row][col] = piece;
                    break;
                }
            }
        }

        return board;
    }
}