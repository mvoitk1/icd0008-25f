using BLL;
using ConsoleUi;
using DAL;

namespace ConsoleApp;

public class GameController
{
    private GameBrain _game;

    public GameController(GameConfiguration config, string p1, string p2)
    {
        _game = new GameBrain(config, p1, p2);
    }

    public GameController(GameState state)
    {
        _game = GameBrain.FromGameState(state);
    }

    public void GameLoop()
    {
        bool gameOver = false;
        var gameRepo = new GameRepositoryJson();

        while (!gameOver)
        {
            Console.Clear();
            Ui.DrawBoard(_game.GetBoard());
            Console.WriteLine(_game.NextMoveByBlue
                ? $"{_game.Player1Name} (sinine, B) vali veerg (1-{_game.Config.BoardWidth}) või [S]alvesta, [Q]uit:"
                : $"{_game.Player2Name} (punane, R) vali veerg (1-{_game.Config.BoardWidth}) või [S]alvesta, [Q]uit:");

            var input = Console.ReadLine()?.Trim().ToUpperInvariant();
            if (input == "Q") break;

            if (input == "S")
            {
                Console.Write("Salvestuse nimi: ");
                var name = Console.ReadLine() ?? "Save";
                gameRepo.Save(_game.ToGameState(name));
                Console.WriteLine("✅ Mäng salvestatud!");
                Console.ReadKey();
                continue;
            }

            if (!int.TryParse(input, out int col) || col < 1 || col > _game.Config.BoardWidth)
                continue;

            if (!_game.MakeMove(col - 1)) continue;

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

        Console.WriteLine("\nMäng läbi!");
        Console.ReadKey();
    }
}