
using MenuSystem;

Console.Write("Hello, let's play connect!\n");

var menu0 = new Menu(title:"Connectx Main Menu", EMenuLevel.Root);
menu0.AddMenuItem("a", "New game", () => 
{
    Console.WriteLine("This has not been implemented yet!");
    // GameStart();
    return "";
});

var menu1 = new Menu(title:"Connectx Main Menu", EMenuLevel.First);
menu1.AddMenuItem("a", "Level1 - Option A, returns b", () =>
{
    Console.WriteLine("Level1 - Option A was called");
    return "b";
});

var menu2 = new Menu(title:"Connectx Main Menu", EMenuLevel.Deep);
menu2.AddMenuItem("a", "Level2 - Option A, returns m", () =>
{
    Console.WriteLine("Level2 - Option A was called");
    return "m";
});

var menu3 = new Menu(title:"Connectx Main Menu", EMenuLevel.Deep);
menu3.AddMenuItem("a", "Level3 - Option A, returns z", () =>
{
    Console.WriteLine("Level3 - Option A was called");
    return "z";
});

menu0.AddMenuItem("1", "Level0 - Go to level1", menu1.Run);

menu1.AddMenuItem("2", "Level1 - Go to level2",  menu2.Run);

menu2.AddMenuItem("3", "Level2 - Go to level3", menu3.Run);

menu0.Run();

Console.WriteLine("You have quit");