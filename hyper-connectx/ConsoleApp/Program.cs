using BLL;
using ConsoleApp.HelperFunctions;
using ConsoleApp.MenuActions;
using DAL;
using MenuSystem;

IRepository<GameConfiguration, string> configRepo;
IRepository<GameState, GameSummary> gameRepo;

configRepo = new ConfigRepositoryJson();
gameRepo = new GameRepositoryJson();

// var dbContext = DbContextFactory.CreateDbContext();
// configRepo = new ConfigRepositoryEF(dbContext);
// gameRepo = new GameRepositoryEF(dbContext);

var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);

mainMenu.AddMenuItem("1", "Alusta uut mängu", () => ChooseGameConfigMenu.Run(configRepo));

mainMenu.AddMenuItem("2", "Konfigureeri uus mängulaud", () => NewConfigurationAction.Run(configRepo));

mainMenu.AddMenuItem("3", "Jätka salvestatud mängu", () => ResumePausedGameAction.Run(gameRepo));

mainMenu.AddMenuItem("4", "Mängude ajalugu", () => ViewFinishedGamesAction.Run(gameRepo));

mainMenu.AddMenuItem("5", "Mänguväljad", () => EditDeleteConfigsAction.Run(configRepo));

mainMenu.AddMenuItem("6", "Kuidas mängida", HowToPlayAction.Run);

mainMenu.AddMenuItem("Q", "Välju mängust", () => "q");

mainMenu.Run();
Console.WriteLine("Mäng suleti. Nägemist!");
