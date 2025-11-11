using BLL;
using DAL;

namespace ConsoleApp.MenuActions;

public class ResumePausedGameAction
{
    public static string Run(IRepository<GameState, GameSummary> gameRepo)
    {
        var saves = gameRepo.List();

        if (saves.Count == 0)
        {
            Console.WriteLine("\nSalvestatud mänge pole.");
            Console.WriteLine("Vajuta Enter, et naasta menüüsse...");
            Console.ReadLine();
            return "";
        }

        while (true)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Pooleliolevad mängud:");
            Console.ResetColor();
            
            var inProgressSaves = saves
                .Where(tuple => tuple.Item2.Status == GameStatus.InProgress)
                .ToList();

            if (inProgressSaves.Count == 0)
            {
                Console.WriteLine("Pooleliolevaid mänge pole.");
                Console.WriteLine("\nVajuta Enter, et naasta põhimenüüsse...");
                Console.ReadLine();
                return "";
            }

            for (int i = 0; i < inProgressSaves.Count; i++)
            {
                var (id, save) = saves[i];
                Console.WriteLine($"{i + 1}) {save.Name} ({save.Player1} vs {save.Player2}) [{save.Status}]");
            }

            Console.WriteLine("\nValikud:");
            Console.WriteLine("  [number] – jätka valitud mängu");
            Console.WriteLine("  D [number] – kustuta mäng");
            Console.WriteLine("  Q – tagasi põhimenüüsse");
            Console.Write("\nSisesta valik: ");

            var input = Console.ReadLine()?.Trim().ToLower();
            if (string.IsNullOrEmpty(input)) continue;

            if (input == "q") return "";

            if (input.StartsWith("d "))
            {
                var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[1], out int deleteIndex) && deleteIndex > 0 && deleteIndex <= saves.Count)
                {
                    var (id, toDelete) = saves[deleteIndex - 1];
                    gameRepo.Delete(toDelete.Id);
                    saves.RemoveAt(deleteIndex - 1);

                    Console.WriteLine($"Mäng '{toDelete.Name}' kustutatud!");
                    Thread.Sleep(1000);
                    continue;
                }

                Console.WriteLine("Vigane kustutamise käsk! Näide: D 2");
                Thread.Sleep(1000);
                continue;
            }

            if (int.TryParse(input, out int index) && index >= 1 && index <= saves.Count)
            {
                var (id, selected) = saves[index - 1];
                var gameState = gameRepo.Load(selected.Id);

                var config = new GameConfiguration
                {
                    Name = gameState.Name,
                    BoardWidth = gameState.BoardWidth,
                    BoardHeight = gameState.BoardHeight,
                    WinCondition = gameState.WinCondition,
                    WrapAround = gameState.WrapAround
                };

                var controller = new GameController(config, gameState);
                controller.GameLoop();
                return "";
            }

            Console.WriteLine("Vigane sisestus!");
            Thread.Sleep(1000);
        }
    }
}
