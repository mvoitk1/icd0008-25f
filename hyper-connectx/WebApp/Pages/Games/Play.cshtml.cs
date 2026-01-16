using System.Diagnostics;
using BLL;
using DAL;
using DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class PlayModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;
    private readonly IRepository<GameConfiguration, string> _configRepo;
    private readonly AppDbContext? _db;

    public PlayModel(
        IRepository<GameState, GameSummary> gameRepo,
        IRepository<GameConfiguration, string> configRepo,
        AppDbContext? db = null)
    {
        _gameRepo = gameRepo;
        _configRepo = configRepo;
        _db = db;
    }

    [BindProperty(SupportsGet = true)]
    public string GameId { get; set; } = default!;

    public GameState State { get; private set; } = default!;
 
    // Always resolve configuration explicitly by ConfigurationId.
    // Never read configuration data from GameState (JSON provider does not embed it).
    public GameConfiguration? Configuration { get; private set; }
 
    public GameBrain Brain { get; private set; } = default!;

    // View-model helpers (no game logic changes)
    public bool IsFinished => State.Status != GameStatus.InProgress;

    public NewModel.InputModel PlayAgainInput { get; private set; } = new();

    [TempData]
    public string? Message { get; set; }

    public enum ViewerRole
    {
        Anonymous = 0,
        Seat0 = 1,
        Seat1 = 2,
        Spectator = 3,
        Admin = 4
    }

    public ViewerRole Role { get; private set; } = ViewerRole.Anonymous;

    public bool ShowConflictBanner { get; private set; }

    public string? EffectiveToken { get; private set; }

    // RemoteLink identity UI helpers
    public bool IsRemoteGame => State.GameMode == EGameMode.RemoteLink;

    public int? YourSeatIndex => Role switch
    {
        ViewerRole.Seat0 => 0,
        ViewerRole.Seat1 => 1,
        _ => null
    };

    public bool? YouAreBlue => YourSeatIndex switch
    {
        0 => true,
        1 => false,
        _ => null
    };

    public string? YouLabel => YouAreBlue switch
    {
        true => "Blue",
        false => "Red",
        _ => null
    };

    public string? OpponentLabel => YouAreBlue switch
    {
        true => "Red",
        false => "Blue",
        _ => null
    };

    public string? YouDotClass => YouAreBlue switch
    {
        true => "cx-dot--blue",
        false => "cx-dot--red",
        _ => null
    };

    public string? OpponentDotClass => YouAreBlue switch
    {
        true => "cx-dot--red",
        false => "cx-dot--blue",
        _ => null
    };

    public bool ShowRemoteIdentityBadge => IsRemoteGame && YouAreBlue is not null;

    public IActionResult OnGet()
    {
        if (string.IsNullOrWhiteSpace(GameId))
        {
            return RedirectToPage("/Games/Resume");
        }

        ShowConflictBanner = Request.Query["conflict"] == "1";

        // Resolve effective token early so we can:
        // - keep it in subsequent form posts
        // - populate JS polling token
        // - optionally canonicalize RemoteLink URL to always include ?t=
        EffectiveToken = ResolveEffectiveTokenFromQueryOrCookie(GameId);

        State = _gameRepo.Load(GameId);
 
        // Resolve template configuration explicitly (works for EF and JSON).
        // If the referenced config was deleted, keep UI functional but avoid throwing.
        if (!string.IsNullOrWhiteSpace(State.ConfigurationId))
        {
            try
            {
                Configuration = _configRepo.Load(State.ConfigurationId);
            }
            catch
            {
                Configuration = null;
            }
        }
 
        // Ensure board exists (EF provider projects it; JSON may have it persisted, but normalize just in case).
        State.Board = ProjectBoard(State.BoardWidth, State.BoardHeight, State.Moves);
 
        Brain = new GameBrain(State);

        // Multiplayer role resolution must not affect local games.
        Role = ViewerRole.Anonymous;

        if (State.GameMode == EGameMode.RemoteLink)
        {
            Role = ResolveViewerRoleFromTokenOrCookie(GameId, EffectiveToken);

            // Canonicalize: RemoteLink play must always keep ?t=... in the URL, otherwise polling is disabled.
            if (!string.IsNullOrWhiteSpace(EffectiveToken) && string.IsNullOrWhiteSpace(Request.Query["t"]))
            {
                return RedirectToPage("/Games/Play", new { gameId = GameId, t = EffectiveToken, conflict = Request.Query["conflict"].ToString() == "1" ? 1 : (int?)null });
            }
        }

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

    public IActionResult OnPostMove(string gameId, string? t, int column, int expectedMoveNumber, Guid clientMoveId)
    {
        GameId = gameId;

        // PRG must preserve token across all redirects (RemoteLink).
        t = string.IsNullOrWhiteSpace(t) ? ResolveEffectiveTokenFromQueryOrCookie(gameId) : t.Trim();

        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        // TEMP logging: prove ONE GameBrain call path per request + clientMoveId.
        Console.WriteLine($"[TEMP][OnPostMove][start] req={requestId} gameId={gameId} clientMoveId={clientMoveId} expectedMoveNumber={expectedMoveNumber} column={column}");

        // Server must NOT generate clientMoveId; it must be provided by client for idempotency correctness.
        if (clientMoveId == Guid.Empty)
        {
            Message = "Invalid move submission.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        var loaded = _gameRepo.Load(gameId);

        // 1) Idempotency check (must be FIRST)
        if (loaded.Moves.Any(m => m.ClientMoveId == clientMoveId))
        {
            Console.WriteLine($"[TEMP][OnPostMove][idempotent-hit] req={requestId} gameId={gameId} clientMoveId={clientMoveId}");
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        // 2) Stale check
        if (expectedMoveNumber != loaded.Moves.Count)
        {
            Console.WriteLine($"[TEMP][OnPostMove][stale] req={requestId} gameId={gameId} clientMoveId={clientMoveId} expected={expectedMoveNumber} actual={loaded.Moves.Count}");
            return RedirectToPage("/Games/Play", new { gameId, t, conflict = 1 });
        }

        // 3) Multiplayer seat/turn enforcement (RemoteLink only)
        if (loaded.GameMode == EGameMode.RemoteLink)
        {
            var role = ResolveViewerRoleFromTokenOrCookie(gameId, t);

            if (role is ViewerRole.Anonymous)
            {
                Message = "Missing or invalid token.";
                return RedirectToPage("/Games/Play", new { gameId, t });
            }

            if (role is ViewerRole.Spectator)
            {
                Message = "Spectators cannot make moves.";
                return RedirectToPage("/Games/Play", new { gameId, t });
            }

            var isBlueTurn = loaded.NextMoveByBlue;
            var isSeat0 = role is ViewerRole.Seat0;
            var isSeat1 = role is ViewerRole.Seat1;

            var isAllowed = (isBlueTurn && isSeat0) || (!isBlueTurn && isSeat1);

            if (!isAllowed)
            {
                Message = "Not your turn.";
                return RedirectToPage("/Games/Play", new { gameId, t });
            }
        }

        // Only reject moves if the game was ALREADY finished before this move attempt.
        // The winning move must always be allowed; GameBrain + ApplyDerivedFieldsFromBrain
        // are responsible for transitioning InProgress -> Finished.
        if (loaded.Status == GameStatus.Finished)
        {
            Message = "Game is finished. No more moves allowed.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        if (column < 0 || column >= loaded.BoardWidth)
        {
            Message = "Invalid column.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        // Only now instantiate GameBrain / do game mutations
        loaded.Board = ProjectBoard(loaded.BoardWidth, loaded.BoardHeight, loaded.Moves);

        Console.WriteLine($"[TEMP][OnPostMove][brain-create] req={requestId} gameId={gameId} clientMoveId={clientMoveId}");
        var brain = new GameBrain(loaded);

        // Human move is only allowed when current player is human
        if (brain.IsCurrentPlayerAI())
        {
            Message = "It is AI's turn.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        Console.WriteLine($"[TEMP][OnPostMove][brain-make-move] req={requestId} gameId={gameId} clientMoveId={clientMoveId} column={column}");
        var ok = brain.MakeMove(column);
        if (!ok)
        {
            Message = "Column is full.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        loaded.Moves.Add(new GameMove { Column = column, ByBlue = !brain.NextMoveByBlue, ClientMoveId = clientMoveId }); // After MakeMove toggles

        ApplyDerivedFieldsFromBrain(loaded, brain);

        // Optional single AI step after human move (H2AI)
        if (loaded.Status == GameStatus.InProgress && brain.IsCurrentPlayerAI())
        {
            var aiColumn = brain.GetAIMove();
            if (aiColumn >= 0 && aiColumn < loaded.BoardWidth)
            {
                Console.WriteLine($"[TEMP][OnPostMove][brain-ai-make-move] req={requestId} gameId={gameId} clientMoveId={clientMoveId} aiColumn={aiColumn}");
            }

            if (aiColumn >= 0 && aiColumn < loaded.BoardWidth && brain.MakeMove(aiColumn))
            {
                // AI move gets its own idempotency key - separate action from the client's submission.
                loaded.Moves.Add(new GameMove { Column = aiColumn, ByBlue = !brain.NextMoveByBlue, ClientMoveId = Guid.NewGuid() });
                ApplyDerivedFieldsFromBrain(loaded, brain);
            }
        }

        try
        {
            _gameRepo.Save(loaded);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return RedirectToPage("/Games/Play", new { gameId, t, conflict = 1 });
        }

        return RedirectToPage("/Games/Play", new { gameId, t });
    }

    private string? ResolveEffectiveTokenFromQueryOrCookie(string gameId)
    {
        // Preferred: query/form (t=...) - but this OnGet only sees query
        var token = Request.Query["t"].ToString();

        // Backward compatibility: fall back to legacy cookie if present
        if (string.IsNullOrWhiteSpace(token))
        {
            Request.Cookies.TryGetValue($"hx_g_{gameId}", out token);
        }

        return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
    }

    private ViewerRole ResolveViewerRoleFromTokenOrCookie(string gameId, string? tokenFromRequest = null)
    {
        if (_db == null) return ViewerRole.Anonymous;

        if (!Guid.TryParse(gameId, out var gid)) return ViewerRole.Anonymous;

        // Preferred: token from query/form (t=...)
        var token = tokenFromRequest;

        // Backward compatibility: fall back to legacy cookie if present
        if (string.IsNullOrWhiteSpace(token))
        {
            Request.Cookies.TryGetValue($"hx_g_{gameId}", out token);
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return ViewerRole.Anonymous;
        }

        byte[] tokenHash;
        try
        {
            tokenHash = MultiplayerTokenService.HashToken(token.Trim());
        }
        catch
        {
            return ViewerRole.Anonymous;
        }

        // Only non-revoked tokens apply.
        var match = _db.GameTokens
            .Where(t => t.GameId == gid && t.RevokedAtUtc == null)
            .Select(t => new { t.TokenType, t.SeatIndex, t.TokenHash })
            .AsEnumerable() // compare in-memory using constant time
            .FirstOrDefault(t => t.TokenHash.Length == tokenHash.Length &&
                                 MultiplayerTokenService.ConstantTimeEquals(t.TokenHash, tokenHash));

        if (match == null) return ViewerRole.Anonymous;

        return match.TokenType switch
        {
            GameTokenType.Admin => ViewerRole.Admin,
            GameTokenType.Spectator => ViewerRole.Spectator,
            GameTokenType.Seat => match.SeatIndex switch
            {
                0 => ViewerRole.Seat0,
                1 => ViewerRole.Seat1,
                _ => ViewerRole.Anonymous
            },
            _ => ViewerRole.Anonymous
        };
    }

    public IActionResult OnPostAIMove(string gameId, string? t, int expectedMoveNumber, Guid clientMoveId)
    {
        GameId = gameId;

        // PRG must preserve token across all redirects (RemoteLink).
        t = string.IsNullOrWhiteSpace(t) ? ResolveEffectiveTokenFromQueryOrCookie(gameId) : t.Trim();

        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        Console.WriteLine($"[TEMP][OnPostAIMove][start] req={requestId} gameId={gameId} clientMoveId={clientMoveId} expectedMoveNumber={expectedMoveNumber}");

        // Server must NOT generate clientMoveId; it must be provided by client for idempotency correctness.
        if (clientMoveId == Guid.Empty)
        {
            Message = "Invalid move submission.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        var loaded = _gameRepo.Load(gameId);

        // 1) Idempotency FIRST
        if (loaded.Moves.Any(m => m.ClientMoveId == clientMoveId))
        {
            Console.WriteLine($"[TEMP][OnPostAIMove][idempotent-hit] req={requestId} gameId={gameId} clientMoveId={clientMoveId}");
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        // 2) Stale check
        if (expectedMoveNumber != loaded.Moves.Count)
        {
            Console.WriteLine($"[TEMP][OnPostAIMove][stale] req={requestId} gameId={gameId} clientMoveId={clientMoveId} expected={expectedMoveNumber} actual={loaded.Moves.Count}");
            return RedirectToPage("/Games/Play", new { gameId, t, conflict = 1 });
        }

        // RemoteLink only: enforce token presence/validity (even though AI move isn't seat-specific).
        if (loaded.GameMode == EGameMode.RemoteLink)
        {
            var role = ResolveViewerRoleFromTokenOrCookie(gameId, t);
            if (role is ViewerRole.Anonymous)
            {
                Message = "Missing or invalid token.";
                return RedirectToPage("/Games/Play", new { gameId, t });
            }
        }

        // Only reject AI moves if the game was ALREADY finished before the attempt.
        // (The move that finishes the game is allowed and will set state.Status via ApplyDerivedFieldsFromBrain.)
        if (loaded.Status == GameStatus.Finished)
        {
            Message = "Game is finished.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        // Only now: instantiate GameBrain / do mutations
        loaded.Board = ProjectBoard(loaded.BoardWidth, loaded.BoardHeight, loaded.Moves);

        Console.WriteLine($"[TEMP][OnPostAIMove][brain-create] req={requestId} gameId={gameId} clientMoveId={clientMoveId}");
        var brain = new GameBrain(loaded);

        if (!brain.IsCurrentPlayerAI())
        {
            Message = "It is a human turn.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        var aiColumn = brain.GetAIMove();

        Console.WriteLine($"[TEMP][OnPostAIMove][brain-make-move] req={requestId} gameId={gameId} clientMoveId={clientMoveId} aiColumn={aiColumn}");
        if (aiColumn < 0 || aiColumn >= loaded.BoardWidth || !brain.MakeMove(aiColumn))
        {
            Message = "AI could not make a move.";
            return RedirectToPage("/Games/Play", new { gameId, t });
        }

        loaded.Moves.Add(new GameMove { Column = aiColumn, ByBlue = !brain.NextMoveByBlue, ClientMoveId = clientMoveId });

        ApplyDerivedFieldsFromBrain(loaded, brain);

        try
        {
            _gameRepo.Save(loaded);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return RedirectToPage("/Games/Play", new { gameId, t, conflict = 1 });
        }

        return RedirectToPage("/Games/Play", new { gameId, t });
    }

    private static void ApplyDerivedFieldsFromBrain(GameState state, GameBrain brain)
    {
        // Authoritative "turn" comes from the brain after the move (it toggles inside MakeMove()).
        state.NextMoveByBlue = brain.NextMoveByBlue;

        // Persist updated board projection (JSON provider relies on the persisted Board on reload;
        // not persisting this causes mismatches between Moves/Board and can break win/finished handling).
        state.Board = ProjectBoard(state.BoardWidth, state.BoardHeight, state.Moves);

        // Persist finished-state deterministically for BOTH win and draw.
        // IMPORTANT: do NOT early-return before updating SavedAt (and any other derived fields added later).
        var win = brain.CheckWin();
        var isDraw = win == null && brain.IsBoardFull();

        state.Status = (win != null || isDraw)
            ? GameStatus.Finished
            : GameStatus.InProgress;

        // If game is finished, there is no "next" move from an authoritative perspective.
        // Keep NextMoveByBlue in sync with the brain (already set above), but also ensure UI can treat finished state correctly
        // via Status. (If later we add Winner/WinningCells fields, they must be persisted here as well.)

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
