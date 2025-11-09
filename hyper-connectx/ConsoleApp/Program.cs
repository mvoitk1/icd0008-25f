using ConsoleApp.MenuActions;
using MenuSystem;

var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);

mainMenu.AddMenuItem("1", "Alusta uut mängu", ChooseGameConfigMenu.Run);

mainMenu.AddMenuItem("2", "Konfigureeri uus mängulaud", NewConfigurationAction.Run);

mainMenu.AddMenuItem("3", "Jätka salvestatud mängu", ResumePausedGameAction.Run);

mainMenu.AddMenuItem("4", "Mängude ajalugu", ViewFinishedGamesAction.Run);

mainMenu.AddMenuItem("5", "Mänguväljad", EditDeleteConfigsAction.Run);

mainMenu.AddMenuItem("6", "Kuidas mängida", HowToPlayAction.Run);

mainMenu.AddMenuItem("Q", "Välju mängust", () => "q");

mainMenu.Run();
Console.WriteLine("Mäng suleti. Nägemist!");
