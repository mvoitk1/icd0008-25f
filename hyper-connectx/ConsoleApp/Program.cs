using ConsoleApp;
using MenuSystem;

Console.WriteLine("Tere tulemast ConnectX mängu!\n");

var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);

mainMenu.AddMenuItem("1", "Alusta uut mängu", () =>
{
    var controller = new GameController();
    controller.GameLoop();
    return ""; 
});

mainMenu.AddMenuItem("Q", "Välju mängust", () =>
{
    Console.WriteLine("Head aega!");
    return "X";
});

mainMenu.Run();

Console.WriteLine("Mäng suleti. Nägemist!");