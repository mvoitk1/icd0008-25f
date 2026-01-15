using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class ReplayModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;

    public ReplayModel(IRepository<GameState, GameSummary> gameRepo)
    {
        _gameRepo = gameRepo;
    }

    [BindProperty(SupportsGet = true)]
    public string GameId { get; set; } = default!;

    // Current move index in replay. 0 = start position (no moves applied).
    // MaxStep = total moves; MaxStep position = final board.
    [BindProperty(SupportsGet = true)]
    public int Step { get; set; } = 0;

    public int MaxStep { get; private set; }

    public GameState State { get; private set; } = default!;

    public int[][] Board { get; private set; } = Array.Empty<int[]>();

    [TempData]
    public string? Message { get; set; }

    public IActionResult OnGet()
    {
        if (string.IsNullOrWhiteSpace(GameId))
        {
            return RedirectToPage("/History");
        }

        State = _gameRepo.Load(GameId);

        // Replay is ONLY for finished games.
        if (State.Status != GameStatus.Finished)
        {
            Message = "Game is not finished. Replay is available only for finished games.";
            return RedirectToPage("/Games/Play", new { gameId = GameId });
        }

        // Normalize step bounds
        MaxStep = State.Moves.Count;
        if (Step < 0) Step = 0;
        if (Step > MaxStep) Step = MaxStep;

        // Project board using only first `Step` moves.
        // IMPORTANT: for wrap-around games, normalize columns the same way as in GameBrain.MakeMove().
        var slice = State.Moves.Take(Step).ToList();
        Board = ProjectBoard(State.BoardWidth, State.BoardHeight, slice, State.WrapAround);

        return Page();
    }

    private static int[][] ProjectBoard(int width, int height, IReadOnlyList<GameMove> moves, bool wrapAround)
    {
        var board = new int[height][];
        for (int y = 0; y < height; y++)
        {
            board[y] = new int[width];
        }

        foreach (var move in moves)
        {
            var col = move.Column;

            if (wrapAround)
            {
                if (width <= 0) continue;
                col = ((col % width) + width) % width;
            }
            else
            {
                if (col < 0 || col >= width) continue;
            }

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
