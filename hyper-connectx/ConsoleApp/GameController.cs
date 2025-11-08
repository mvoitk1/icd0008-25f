using BLL;
using ConsoleUi;

namespace ConsoleApp;

public class GameController
{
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

    public void GameLoop()
    {
        bool gameOver = false;

        while (!gameOver)
        {
            Console.Clear();
            Ui.DrawBoard(_gameState.GetBoard());
            Console.WriteLine(_gameState.NextMoveByBlue
                ? $"{_gameState.Player1Name} (sinine, S) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):"
                : $"{_gameState.Player2Name} (punane, P) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):");

            if (!int.TryParse(Console.ReadLine(), out int col) || col < 1 || col > _gameState.GameConfiguration.BoardWidth)
                continue;

            var colIndex = col - 1;

            var currentPlayerState = _gameState.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;

            AnimateDrop(colIndex, currentPlayerState);

            bool valid = _gameState.MakeMove(colIndex);
            if (!valid) continue;

            var winningCells = _gameState.CheckWin();
            if (winningCells != null)
            {
                Ui.AnimateWin(_gameState.GetBoard(), winningCells);
                Console.WriteLine(_gameState.NextMoveByBlue
                    ? $"{_gameState.Player2Name} (punane) võitis!"
                    : $"{_gameState.Player1Name} (sinine) võitis!");
                gameOver = true;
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

}