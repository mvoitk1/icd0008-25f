using BLL;
using ConsoleApp;
using MenuSystem;

Console.WriteLine("Tere tulemast ConnectX mängu!\n");

// --- Menüüde loomine ---
Console.ForegroundColor = ConsoleColor.Yellow;
var mainMenu = new Menu(title: "ConnectX Main Menu", EMenuLevel.Root);
Console.ResetColor();

var chooseGameConfMenu = new Menu(title: "Vali mängukonfiguratsioon", EMenuLevel.First);

// --- Alammenüü: eeldefineeritud klassikaline mäng ---
chooseGameConfMenu.AddMenuItem("1", DefaultGameConfigs.Classic.Name, () =>
{
    var wrapAround = AskYesNo("\nKas vasak ja parem äär on naabrid? (y/n): ");

    var baseConf = DefaultGameConfigs.Classic;
    var config = new GameConfiguration
    {
        Name = baseConf.Name,
        BoardWidth = baseConf.BoardWidth,
        BoardHeight = baseConf.BoardHeight,
        WinCondition = baseConf.WinCondition,
        WrapAround = wrapAround
    };

    var controller = new GameController(config); // <-- vt all “GameController” ülekoormus
    controller.GameLoop();
    return "";
});

chooseGameConfMenu.AddMenuItem("Q", "Tagasi põhimenüüsse", () => "q");

// --- Põhimenüü ---
mainMenu.AddMenuItem("1", "Alusta uut mängu", () =>
{
    chooseGameConfMenu.Run();
    return "";
});

mainMenu.AddMenuItem("2", "Konfigureeri uus mängulaud", () =>
{
    Console.WriteLine("\nMängulaua seadistamine...");
    var cols = AskInt("\nSisesta veergude arv: ", min: 3);
    var rows = AskInt("\nSisesta ridade arv: ", min: 3);
    var win = AskInt("\nSisesta võidu parameeter: ", min: 3);
    var name = AskNonEmpty("\nSisesta mänguvälja nimi: ");

    Console.WriteLine($"\nUus konfiguratsioon:");
    Console.WriteLine($"- Mänguvälja nimi: {name}");
    Console.WriteLine($"- Veerud: {cols}");
    Console.WriteLine($"- Read: {rows}");
    Console.WriteLine($"- Võidutingimus: {win}");
    Console.WriteLine("\nSeaded salvestatud!\n");

    // TODO: siia võid salvestada JSON-i/EF-i
    // var custom = new GameConfiguration { Name = name, BoardWidth = cols, BoardHeight = rows, WinCondition = win, WrapHorizontal = false };

    Console.WriteLine("Vajuta Enter, et naasta põhimenüüsse...");
    Console.ReadLine();
    return "";
});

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

mainMenu.AddMenuItem("5", "Kuidas mängida", () =>
{
    Console.Clear();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("📘 Kuidas mängida ConnectX:");
    Console.ResetColor();
    Console.WriteLine(@"
Eesmärk: Ole esimene mängija, kes ühendab järjest X oma ketast horisontaalselt, vertikaalselt või diagonaalselt.
Käigud: Iga mängija valib kordamööda veeru numbri. Ketas langeb automaatselt alla esimesse tühja kohta.
Erivariandid: Kui 'wrap-around' on lubatud, loetakse vasak ja parem äär ühendatuks.

Naudi mängu ja strateegitse targalt!");
    Console.WriteLine("\nVajuta Enter, et naasta põhimenüüsse...");
    Console.ReadLine();
    return "";
});

mainMenu.AddMenuItem("Q", "Välju mängust", () =>
{
    Console.WriteLine("Head aega!");
    return "q";
});

mainMenu.Run();
Console.WriteLine("Mäng suleti. Nägemist!");

// ----------------- Kohalikud abifunktsioonid -----------------

static int AskInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        if (!int.TryParse(s, out var val))
        {
            Console.WriteLine("Palun sisesta number!");
            continue;
        }
        if (val < min)
        {
            Console.WriteLine($"Väärtus peab olema ≥ {min}!");
            continue;
        }
        if (val > max)
        {
            Console.WriteLine($"Väärtus peab olema ≤ {max}!");
            continue;
        }
        return val;
    }
}

static bool AskYesNo(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
        if (s == "y" || s == "j" || s == "yes") return true;   // toetame ka 'j'
        if (s == "n" || s == "no") return false;
        Console.WriteLine("Palun sisesta 'y' või 'n'.");
    }
}

static string AskNonEmpty(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
        Console.WriteLine("Väärtus ei tohi olla tühi!");
    }
}
