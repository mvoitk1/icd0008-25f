using BLL;
using ConsoleUi;
using DAL;

namespace ConsoleApp.MenuActions;

public class ViewFinishedGamesAction
{
    public static string Run(IRepository<GameState, GameSummary> gameRepo)
    {
        var games = gameRepo.List()
            .Where(tuple => tuple.Item2.Status == GameStatus.Finished)
            .ToList();

        if (games.Count == 0)
        {
            Console.WriteLine("\nLõpetatud mänge pole.");
            Console.WriteLine("Vajuta Enter, et naasta menüüsse...");
            Console.ReadLine();
            return "back";
        }

        Console.Clear();
        Console.WriteLine("Vali mäng, mida vaadata:\n");
        for (int i = 0; i < games.Count; i++)
        {
            var summary = games[i].Item2;
            Console.WriteLine($"{i + 1}) {summary.Name} ({summary.Player1} vs {summary.Player2}) - {summary.SavedAt:g}");
        }

        Console.Write("\nVali number: ");
        if (!int.TryParse(Console.ReadLine(), out int index) || index < 1 || index > games.Count)
        {
            Console.WriteLine("Vigane sisestus!");
            Thread.Sleep(1000);
            return "back";
        }

        var (id, selected) = games[index - 1];
        var gameState = gameRepo.Load(selected.Id);

        Console.Clear();
        Console.WriteLine($"Avatud mäng: {gameState.Name}\n");
        Thread.Sleep(500);

        ViewReplay(gameState);
        return "back";
    }

    private static void ViewReplay(GameState gameState)
    {
        var moves = gameState.Moves;
        var totalMoves = moves.Count;

        if (totalMoves == 0)
        {
            Console.WriteLine("Sellel mängul pole salvestatud käike.");
            Console.ReadLine();
            return;
        }

        int currentMoveIndex = -1;
        var board = new EBoardState[gameState.BoardHeight, gameState.BoardWidth];
        bool running = true;

        while (running)
        {
            Console.Clear();
            Ui.DrawBoard(board);
            Console.WriteLine($"\nKäik: {currentMoveIndex + 1}/{totalMoves}");
            Console.WriteLine("← eelmine | → järgmine | Q = tagasi menüüsse");

            var key = Console.ReadKey(intercept: true).Key;

            switch (key)
            {
                case ConsoleKey.RightArrow:
                    if (currentMoveIndex < totalMoves - 1)
                    {
                        currentMoveIndex++;
                        ApplyMove(board, gameState, moves[currentMoveIndex]);
                    }
                    break;

                case ConsoleKey.LeftArrow:
                    if (currentMoveIndex >= 0)
                    {
                        currentMoveIndex--;
                        board = RebuildBoard(gameState, moves.Take(currentMoveIndex + 1).ToList());
                    }
                    break;

                case ConsoleKey.Q:
                case ConsoleKey.Enter:
                    running = false;
                    break;
            }
        }

        Console.Clear();
        Console.WriteLine("Tagasi menüüsse...");
        Thread.Sleep(500);
    }

    private static void ApplyMove(EBoardState[,] board, GameState state, GameMove move)
    {
        for (int row = 0; row < state.BoardHeight; row++)
        {
            if (board[row, move.Column] == EBoardState.Empty)
            {
                board[row, move.Column] = move.ByBlue ? EBoardState.Blue : EBoardState.Red;
                break;
            }
        }
    }

    private static EBoardState[,] RebuildBoard(GameState state, List<GameMove> moves)
    {
        var newBoard = new EBoardState[state.BoardHeight, state.BoardWidth];

        foreach (var move in moves)
        {
            for (int row = 0; row < state.BoardHeight; row++)
            {
                if (newBoard[row, move.Column] == EBoardState.Empty)
                {
                    newBoard[row, move.Column] = move.ByBlue ? EBoardState.Blue : EBoardState.Red;
                    break;
                }
            }
        }

        return newBoard;
    }
}
