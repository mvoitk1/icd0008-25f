using ConsoleApp.MenuActions;
using MenuSystem;

Console.WriteLine("Tere tulemast ConnectX mängu!\n");

var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);

mainMenu.AddMenuItem("1", "Alusta uut mängu", () =>
{
    ChooseGameConfigMenu.Run();
    return "";
});

mainMenu.AddMenuItem("2", "Konfigureeri uus mängulaud", NewConfigurationAction.Run);

mainMenu.AddMenuItem("3", "Jätka salvestatud mängu", () =>
{
    Console.WriteLine("Salvestatud mänge pole");
    Console.WriteLine("Vali mäng");
    return "";
});

mainMenu.AddMenuItem("4", "Mängude ajalugu", () =>
{
    Console.WriteLine("Salvestatud mänge pole");
    Console.WriteLine("Vali mäng");
    return "";
});

mainMenu.AddMenuItem("5", "Mänguväljad", EditDeleteConfigsAction.Run);

mainMenu.AddMenuItem("6", "Kuidas mängida", HowToPlayAction.Run);

mainMenu.AddMenuItem("Q", "Välju mängust", () =>
{
    Console.WriteLine("Head aega!");
    return "q";
});

mainMenu.Run();
Console.WriteLine("Mäng suleti. Nägemist!");
