using BLL;
using DAL;
using DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace WebApp.Pages.Games;

[IgnoreAntiforgeryToken]
public class StateModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;
    private readonly AppDbContext? _db;

    public StateModel(IRepository<GameState, GameSummary> gameRepo, AppDbContext? db = null)
    {
        _gameRepo = gameRepo;
        _db = db;
    }

    // GET /Games/State/{gameId}?t=...
    // For RemoteLink games token is required (seat/admin/spectator).
    // Local games must remain unchanged and do not use this endpoint.
    public async Task<IActionResult> OnGetAsync(Guid gameId, string? t, CancellationToken ct)
    {
        // Never cache polling responses (fixes stale polling in browsers/proxies).
        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Expires"] = "0";

        if (_db == null)
        {
            // Token mechanism exists only for EF multiplayer; keep endpoint simple and explicit.
            return NotFound(new { error = "State endpoint requires EF persistence." });
        }

        // Validate token first (and only then load state).
        // Primary: query parameter t=...
        // Optional fallback: legacy cookie (for backward compatibility only)
        var token = t;

        if (string.IsNullOrWhiteSpace(token))
        {
            HttpContext.Request.Cookies.TryGetValue($"hx_g_{gameId}", out token);
        }

        var isDev = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();

        if (string.IsNullOrWhiteSpace(token))
        {
            if (isDev)
            {
                Console.WriteLine($"State HIT gameId={gameId} tokenOk=false moveNumber=?");
            }
            return new UnauthorizedObjectResult(new { error = "Missing token." });
        }

        var isValid = await ValidateAnyTokenAsync(_db, gameId, token.Trim(), ct);
        if (!isValid)
        {
            if (isDev)
            {
                Console.WriteLine($"State HIT gameId={gameId} tokenOk=false moveNumber=?");
            }
            return new UnauthorizedObjectResult(new { error = "Invalid token." });
        }

        var state = _gameRepo.Load(gameId.ToString());
        var moveNumber = state.Moves.Count;

        // Defensive: do not enable polling for local games.
        if (state.GameMode != EGameMode.RemoteLink)
        {
            if (isDev)
            {
                Console.WriteLine($"State HIT gameId={gameId} tokenOk=true moveNumber={moveNumber} (not-remote)");
            }
            return NotFound(new { error = "State endpoint is only for remote-link games." });
        }

        if (isDev)
        {
            Console.WriteLine($"State HIT gameId={gameId} tokenOk=true moveNumber={moveNumber}");
        }

        return new JsonResult(new
        {
            gameId = state.Id,
            status = state.Status.ToString(),
            moveNumber,
            currentTurnSeatIndex = state.NextMoveByBlue ? 0 : 1,
            isFinished = state.Status != GameStatus.InProgress
        });
    }

    private static async Task<bool> ValidateAnyTokenAsync(AppDbContext db, Guid gameId, string token, CancellationToken ct)
    {
        byte[] tokenHash;
        try
        {
            tokenHash = MultiplayerTokenService.HashToken(token);
        }
        catch
        {
            return false;
        }

        var matches = await db.GameTokens
            .AsNoTracking()
            .Where(t => t.GameId == gameId && t.RevokedAtUtc == null)
            .Select(t => t.TokenHash)
            .ToListAsync(ct);

        foreach (var h in matches)
        {
            if (h.Length == tokenHash.Length && MultiplayerTokenService.ConstantTimeEquals(h, tokenHash))
            {
                return true;
            }
        }

        return false;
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
