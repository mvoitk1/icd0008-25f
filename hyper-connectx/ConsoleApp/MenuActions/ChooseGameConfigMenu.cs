using BLL;
using ConsoleApp.HelperFunctions;
using DAL;
using MenuSystem;

namespace ConsoleApp.MenuActions;

public class ChooseGameConfigMenu
{
    public static string Run(IRepository<GameConfiguration, string> configRepo)
    {
        var chooseGameConfMenu = new Menu(title: "Vali mängukonfiguratsioon", EMenuLevel.First);

        chooseGameConfMenu.AddMenuItem("1", DefaultGameConfigs.Classic.Name, () =>
        {
    
            var wrapAround = InputHelper.AskYesNo("\nKas vasak ja parem äär on naabrid? (y/n): ");

            var baseConf = DefaultGameConfigs.Classic;
    
            var config = new GameConfiguration
            {
                Name = baseConf.Name,
                BoardWidth = baseConf.BoardWidth,
                BoardHeight = baseConf.BoardHeight,
                WinCondition = baseConf.WinCondition,
                WrapAround = wrapAround
            };

            var controller = new GameController(config);
            controller.GameLoop();
            return "";
        });

        int index = 2;
        var configFiles = configRepo.List();

        foreach (var (configId, configName) in configFiles)
        {
            var key = index.ToString();
            var displayName = configName;

            chooseGameConfMenu.AddMenuItem(key, displayName, () =>
            {
                var config = configRepo.Load(configId);

                var wrap = InputHelper.AskYesNo("Kas tahad mängida silinder connecti? (y/n) ");
                config.WrapAround = wrap;

                Console.WriteLine($"\nValitud mänguväli: {config.Name}");
                var controller = new GameController(config);
                controller.GameLoop();

                return "";
            });

            index++;
        }
        chooseGameConfMenu.AddMenuItem("Q", "Tagasi põhimenüüsse", () => "q");
        
        chooseGameConfMenu.Run();
        return "";
    }
}