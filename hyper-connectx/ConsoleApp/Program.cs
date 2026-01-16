using BLL;
using ConsoleApp.HelperFunctions;
using ConsoleApp.MenuActions;
using DAL;
using MenuSystem;

IRepository<GameConfiguration, string> configRepo;
IRepository<GameState, GameSummary> gameRepo;

// Persistence provider selection is wiring-only.
// Switch by setting environment variable: HX_PERSISTENCE_PROVIDER=EF|JSON
// Default: JSON
var provider = (Environment.GetEnvironmentVariable("HX_PERSISTENCE_PROVIDER") ?? "JSON").Trim();

Console.WriteLine($"[Startup] Persistence provider: {provider}");
Console.WriteLine($"[Startup] JSON root: {FileSystemHelpers.GetSharedJsonRootDirectory()}");

if (provider.Equals("EF", StringComparison.OrdinalIgnoreCase))
{
    var dbContext = DbContextFactory.CreateDbContext();
    configRepo = new ConfigRepositoryEF(dbContext);
    gameRepo = new GameRepositoryEF(dbContext);
}
else if (provider.Equals("JSON", StringComparison.OrdinalIgnoreCase))
{
    configRepo = new ConfigRepositoryJson();
    gameRepo = new GameRepositoryJson();
}
else
{
    throw new InvalidOperationException($"Unknown HX_PERSISTENCE_PROVIDER '{provider}'. Expected EF or JSON.");
}


var classic = DefaultGameConfigs.Classic;

// check by name or ID, both are ok
var configs = configRepo.List();
if (configs.All(x => x.Item2 != classic.Name))
{
    configRepo.Save(classic);
}

var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);

mainMenu.AddMenuItem("1", "Alusta uut mängu", () => ChooseGameConfigMenu.Run(configRepo, gameRepo));

mainMenu.AddMenuItem("2", "Konfigureeri uus mängulaud", () => NewConfigurationAction.Run(configRepo, gameRepo));

mainMenu.AddMenuItem("3", "Jätka salvestatud mängu", () => ResumePausedGameAction.Run(gameRepo, configRepo));

mainMenu.AddMenuItem("4", "Mängude ajalugu", () => ViewFinishedGamesAction.Run(gameRepo));

mainMenu.AddMenuItem("5", "Mänguväljad", () => EditDeleteConfigsAction.Run(configRepo));

mainMenu.AddMenuItem("6", "Kuidas mängida", HowToPlayAction.Run);

mainMenu.AddMenuItem("Q", "Välju mängust", () => "q");

var result = mainMenu.Run();
if (result == "q")
{
    Console.WriteLine("Mäng suleti. Nägemist!");
}
