using BLL;
using ConsoleUi;

namespace ConsoleApp;

public class GameController
{
    private readonly GameBrain _game;

    public GameController()
    {
        var config = new GameConfiguration
        {
            BoardWidth = 7,
            BoardHeight = 6,
            WinCondition = 4
        };

        Console.Write("Sisesta mängija 1 nimi (sinine): ");
        var p1 = Console.ReadLine() ?? "Player 1";
        Console.Write("Sisesta mängija 2 nimi (punane): ");
        var p2 = Console.ReadLine() ?? "Player 2";

        _game = new GameBrain(config, p1, p2);
    }

    public void GameLoop()
    {
        bool gameOver = false;

        while (!gameOver)
        {
            Console.Clear();
            Ui.DrawBoard(_game.GetBoard());
            Console.WriteLine(_game.NextMoveByBlue
                ? $"{_game.Player1Name} (sinine, B) vali veerg (1-{_game.Config.BoardWidth}):"
                : $"{_game.Player2Name} (punane, R) vali veerg (1-{_game.Config.BoardWidth}):");

            if (!int.TryParse(Console.ReadLine(), out int col) || col < 1 || col > _game.Config.BoardWidth)
                continue;

            bool valid = _game.MakeMove(col - 1);
            if (!valid) continue;

            if (_game.CheckWin())
            {
                Console.Clear();
                Ui.DrawBoard(_game.GetBoard());
                Console.WriteLine(_game.NextMoveByBlue
                    ? $"{_game.Player2Name} (punane) võitis!"
                    : $"{_game.Player1Name} (sinine) võitis!");
                gameOver = true;
            }
        }

        Console.WriteLine("\nMäng läbi! Vajuta suvalist klahvi, et väljuda.");
        Console.ReadKey();
    }
}