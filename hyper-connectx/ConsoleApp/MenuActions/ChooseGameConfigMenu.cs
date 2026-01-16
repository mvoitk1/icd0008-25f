using BLL;
using ConsoleApp.HelperFunctions;
using DAL;
using MenuSystem;

namespace ConsoleApp.MenuActions;

public class ChooseGameConfigMenu
{
    public static string Run(
        IRepository<GameConfiguration, string> configRepo,
        IRepository<GameState, GameSummary> gameRepo)
    {
        var chooseGameConfMenu = new Menu("Vali mängukonfiguratsioon", EMenuLevel.First);

        // === CLASSIC 6x7 ===
        chooseGameConfMenu.AddMenuItem("1", DefaultGameConfigs.Classic.Name, () =>
        {
            var wrapAround = InputHelper.AskYesNo("\nKas vasak ja parem äär on naabrid? (y/n): ");
            var playerTypes = SelectPlayerTypes();
        
            var baseConf = DefaultGameConfigs.Classic;
        
            // Kontrollime DB-st, kas juba olemas
            var existing = configRepo
                .List()
                .FirstOrDefault(x => x.Item2 == baseConf.Name);
        
            Guid configId;
        
            if (!string.IsNullOrEmpty(existing.id))
            {
                // Juba olemas → kasuta olemasolevat Guidi
                configId = Guid.Parse(existing.id);
            }
            else
            {
                // Pole olemas → salvesta esimest korda
                configId = Guid.NewGuid();
        
                var newConfig = new GameConfiguration
                {
                    Id = configId,
                    Name = baseConf.Name,
                    BoardWidth = baseConf.BoardWidth,
                    BoardHeight = baseConf.BoardHeight,
                    WinCondition = baseConf.WinCondition,
                    WrapAround = wrapAround
                };
        
                configRepo.Save(newConfig);
            }
        
            // Mida GameController kasutab
            var configToUse = new GameConfiguration
            {
                Id = configId,
                Name = baseConf.Name,
                BoardWidth = baseConf.BoardWidth,
                BoardHeight = baseConf.BoardHeight,
                WinCondition = baseConf.WinCondition,
                WrapAround = wrapAround
            };
        
            var controller = new GameController(configToUse, playerTypes.Item1, playerTypes.Item2, gameRepo, configRepo);
            controller.GameLoop();
        
            return "q";
        });


        // === DYNAMIC CONFIGS FROM REPO ===

        int index = 2;
        var configFiles = configRepo.List();

        foreach (var (configId, configName) in configFiles)
        {
            // Ära näita Classic kordust
            if (configName == DefaultGameConfigs.Classic.Name) continue;

            var key = index.ToString();
            var displayName = configName;

            chooseGameConfMenu.AddMenuItem(key, displayName, () =>
            {
                var config = configRepo.Load(configId);
            
                // küsi wrap
                var wrap = InputHelper.AskYesNo("Kas tahad mängida silinder connecti? (y/n) ");
                config.WrapAround = wrap;
                
                // küsi mängijate tüübid
                var playerTypes = SelectPlayerTypes();
            
                Console.WriteLine($"\nValitud mänguväli: {config.Name}");
            
                var controller = new GameController(config, playerTypes.Item1, playerTypes.Item2, gameRepo, configRepo);
                controller.GameLoop();
            
                return "q";
            });

            index++;
        }

        chooseGameConfMenu.AddMenuItem("Q", "Tagasi põhimenüüsse", () => "q");
        
        chooseGameConfMenu.Run();
        return "back";
    }
        
        /// <summary>
        /// Prompts user to select player types for both players
        /// </summary>
        /// <returns>Tuple of (Player1Type, Player2Type)</returns>
        private static (EPlayerType, EPlayerType) SelectPlayerTypes()
        {
            Console.WriteLine("\nVali mängijate tüübid:");
            Console.WriteLine("1. Mängija 1 (sinine): Inimene");
            Console.WriteLine("2. Mängija 1 (sinine): AI");
            Console.Write("Sisesta valik (1/2): ");
            var p1Choice = Console.ReadLine()?.Trim();
            var player1Type = (p1Choice == "2") ? EPlayerType.Computer : EPlayerType.Human;
        
            Console.WriteLine("\nVali mängijate tüübid:");
            Console.WriteLine("1. Mängija 2 (punane): Inimene");
            Console.WriteLine("2. Mängija 2 (punane): AI");
            Console.Write("Sisesta valik (1/2): ");
            var p2Choice = Console.ReadLine()?.Trim();
            var player2Type = (p2Choice == "2") ? EPlayerType.Computer : EPlayerType.Human;
        
            return (player1Type, player2Type);
        }
}
