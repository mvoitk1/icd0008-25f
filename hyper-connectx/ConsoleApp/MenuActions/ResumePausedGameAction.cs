using BLL;
using DAL;

namespace ConsoleApp.MenuActions;

    public class ResumePausedGameAction
    {
        public static string Run(
        IRepository<GameState, GameSummary> gameRepo,
        IRepository<GameConfiguration, string> configRepo)
    {
        while (true)
        {
            var saves = gameRepo.List(); // ALWAYS REFRESH

            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Pooleliolevad mängud:");
            Console.ResetColor();

            var inProgress = saves
                .Where(s => s.Item2.Status == GameStatus.InProgress)
                .ToList();

            if (inProgress.Count == 0)
            {
                Console.WriteLine("Pooleliolevaid mänge pole.");
                Console.WriteLine("\nVajuta Enter, et naasta põhimenüüsse...");
                Console.ReadLine();
                return "back";
            }

            for (int i = 0; i < inProgress.Count; i++)
            {
                var (id, save) = inProgress[i];
                Console.WriteLine($"{i + 1}) {save.Name} ({save.Player1} vs {save.Player2}) [{save.Status}]");
            }

            Console.WriteLine("\nValikud:");
            Console.WriteLine("  [number] – jätka valitud mängu");
            Console.WriteLine("  D [number] – kustuta mäng");
            Console.WriteLine("  Q – tagasi põhimenüüsse");
            Console.Write("\nSisesta valik: ");

            var input = Console.ReadLine()?.Trim().ToLower();
            if (string.IsNullOrEmpty(input)) continue;

            if (input == "q") return "back";

            if (input.StartsWith("d "))
            {
                var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[1], out int deleteIndex) &&
                    deleteIndex > 0 && deleteIndex <= inProgress.Count)
                {
                    var (id, toDelete) = inProgress[deleteIndex - 1];
                    gameRepo.Delete(toDelete.Id);

                    Console.WriteLine($"Mäng '{toDelete.Name}' kustutatud!");
                    Thread.Sleep(1000);
                    continue;
                }

                Console.WriteLine("Vigane kustutamise käsk! Näide: D 2");
                Thread.Sleep(1000);
                continue;
            }

            if (int.TryParse(input, out int index) &&
                index >= 1 && index <= inProgress.Count)
            {
                var (id, selected) = inProgress[index - 1];
                var gameState = gameRepo.Load(selected.Id);

                Guid configId;

                if (!string.IsNullOrWhiteSpace(gameState.ConfigurationId)
                    && Guid.TryParse(gameState.ConfigurationId, out configId))
                {
                    // OK
                }
                else
                {
                    // Try find config by name
                    var existing = configRepo.List()
                        .FirstOrDefault(c => c.Item2 == gameState.Name);

                    if (existing != default)
                    {
                        configId = Guid.Parse(existing.Item1);
                    }
                    else
                    {
                        // Fallback default
                        configId = Guid.NewGuid();
                    }
                }

                var config = new GameConfiguration
                {
                    Id = configId,
                    Name = gameState.Name,
                    BoardWidth = gameState.BoardWidth,
                    BoardHeight = gameState.BoardHeight,
                    WinCondition = gameState.WinCondition,
                    WrapAround = gameState.WrapAround
                };

                var controller = new GameController(config, gameState, gameRepo, configRepo);
                controller.GameLoop();
                return "back";
            }

            Console.WriteLine("Vigane sisestus!");
            Thread.Sleep(1000);
        }
    }
}
