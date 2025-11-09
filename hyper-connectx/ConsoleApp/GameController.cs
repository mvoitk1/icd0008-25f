using BLL;
using ConsoleUi;
using DAL;

namespace ConsoleApp;

public class GameController
{
    private readonly List<GameMove> _moves = new();
    private readonly GameBrain _gameState;

    public GameController()
        : this(new GameConfiguration
        {
            Name = "Classic 6x7",
            BoardWidth = 7,
            BoardHeight = 6,
            WinCondition = 4,
            WrapAround = false
        })
    { }

    public GameController(GameConfiguration config)
    {
        Console.Write("Sisesta mängija 1 nimi (sinine): ");
        var p1 = Console.ReadLine() ?? "Player 1";
        Console.Write("Sisesta mängija 2 nimi (punane): ");
        var p2 = Console.ReadLine() ?? "Player 2";

        _gameState = new GameBrain(config, p1, p2);
    }
    
    public GameController(GameConfiguration config, GameState savedState)
    {
        _gameState = new GameBrain(config, savedState.Player1Name, savedState.Player2Name)
        {
            NextMoveByBlue = savedState.NextMoveByBlue
        };

        var restoredBoard = new EBoardState[config.BoardHeight, config.BoardWidth];
        for (int y = 0; y < config.BoardHeight; y++)
        for (int x = 0; x < config.BoardWidth; x++)
        {
            var value = savedState.Board[y][x];
            restoredBoard[y, x] = value switch
            {
                1 => EBoardState.Blue,
                2 => EBoardState.Red,
                _ => EBoardState.Empty
            };
        }

        _gameState.SetBoard(restoredBoard);

        Console.WriteLine($"\nJätkad mängu: {savedState.Name}");
        Thread.Sleep(1000);
    }


    public void GameLoop()
    {
        bool gameOver = false;

        while (!gameOver)
        {
            Console.Clear();
            Ui.DrawBoard(_gameState.GetBoard());
            
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\n(Q) Välju mängust");
            Console.ResetColor();
            
            Console.WriteLine(_gameState.NextMoveByBlue
                ? $"{_gameState.Player1Name} (sinine, S) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):"
                : $"{_gameState.Player2Name} (punane, P) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):");

            var input = Console.ReadLine()?.Trim().ToLower();

            if (input == "q")
            {
                if (AskSaveBeforeExit())
                    SaveCurrentGame();

                Console.WriteLine("\nMäng lõpetatud.");
                Thread.Sleep(1000);
                return;
            }

            if (!int.TryParse(input, out int col) || col < 1 || col > _gameState.GameConfiguration.BoardWidth)
                continue;

            var colIndex = col - 1;

            var currentPlayerState = _gameState.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;

            AnimateDrop(colIndex, currentPlayerState);

            bool valid = _gameState.MakeMove(colIndex);
            if (!valid) continue;
            _moves.Add(new GameMove
            {
                Column = colIndex,
                ByBlue = !_gameState.NextMoveByBlue
            });

            var winningCells = _gameState.CheckWin();
            if (winningCells != null)
            {
                Ui.AnimateWin(_gameState.GetBoard(), winningCells);
                Console.WriteLine(_gameState.NextMoveByBlue
                    ? $"{_gameState.Player2Name} (punane) võitis!"
                    : $"{_gameState.Player1Name} (sinine) võitis!");
                gameOver = true;
                SaveCurrentGame(finished: true);
            }
        }

        Console.WriteLine("\nMäng läbi! Vajuta suvalist klahvi, et väljuda.");
        Console.ReadKey();
    }
    
    private void AnimateDrop(int col, EBoardState state)
    {
        var board = _gameState.GetBoard();
        int height = _gameState.GameConfiguration.BoardHeight;

        for (int row = height - 1; row >= 0; row--)
        {
            if (row < height - 1 && board[row + 1, col] != EBoardState.Empty)
                break;

            var tempBoard = (EBoardState[,])board.Clone();
            tempBoard[row, col] = state;

            Ui.DrawBoard(tempBoard);
            Thread.Sleep(80);
        }
    }
    
    private bool AskSaveBeforeExit()
    {
        Console.Write("\nKas soovid mängu salvestada enne väljumist? (y/n): ");
        var answer = Console.ReadLine()?.Trim().ToLower();
        return answer == "y" || answer == "yes" || answer == "j";
    }

    private void SaveCurrentGame(bool finished = false)
    {
        var repo = new GameRepositoryJson();

        var state = new GameState
        {
            Name = _gameState.GameConfiguration.Name,
            Player1Name = _gameState.Player1Name,
            Player2Name = _gameState.Player2Name,
            NextMoveByBlue = _gameState.NextMoveByBlue,
            BoardWidth = _gameState.GameConfiguration.BoardWidth,
            BoardHeight = _gameState.GameConfiguration.BoardHeight,
            WinCondition = _gameState.GameConfiguration.WinCondition,
            WrapAround = _gameState.GameConfiguration.WrapAround,
            Board = ConvertBoard(_gameState.GetBoard()),
            Moves = _moves,
            Status = finished ? GameStatus.Finished : GameStatus.InProgress
        };

        repo.Save(state);
        Console.WriteLine(finished ? "\nMäng salvestatud ajalukku!" : "\nMäng salvestatud!");
        Thread.Sleep(1000);
    }

    private int[][] ConvertBoard(EBoardState[,] board)
    {
        int height = board.GetLength(0);
        int width = board.GetLength(1);
        var result = new int[height][];

        for (int y = 0; y < height; y++)
        {
            result[y] = new int[width];
            for (int x = 0; x < width; x++)
                result[y][x] = (int)board[y, x];
        }

        return result;
    }

}