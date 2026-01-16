using BLL;
using ConsoleApp.HelperFunctions;
using DAL;

namespace ConsoleApp.MenuActions;

public class NewConfigurationAction
{
    public static string Run(IRepository<GameConfiguration, string> configRepo, IRepository<GameState, GameSummary> gameRepo)
    {
        Console.WriteLine("\nMängulaua seadistamine...");
        var cols = InputHelper.AskInt("\nSisesta veergude arv: ", min: 3);
        var rows = InputHelper.AskInt("\nSisesta ridade arv: ", min: 3);
        var win = InputHelper.AskInt("\nSisesta võidu parameeter: ", min: 3);
        var name = InputHelper.AskNonEmpty("\nSisesta mänguvälja nimi: ");
        var wrap = InputHelper.AskYesNo("\nKas vasak ja parem äär on naabrid? (y/n): ");
        
        // Ask for player types
        var playerTypes = SelectPlayerTypes();

        Console.WriteLine($"\nUus konfiguratsioon:");
        Console.WriteLine($"- Mänguvälja nimi: {name}");
        Console.WriteLine($"- Veerud: {cols}");
        Console.WriteLine($"- Read: {rows}");
        Console.WriteLine($"- Võidutingimus: {win}");
        Console.WriteLine($"- Silinderlaud: {(wrap ? "Jah" : "Ei")}");
        Console.WriteLine($"- Mängija 1 (sinine): {(playerTypes.Item1 == EPlayerType.Computer ? "AI" : "Inimene")}");
        Console.WriteLine($"- Mängija 2 (punane): {(playerTypes.Item2 == EPlayerType.Computer ? "AI" : "Inimene")}");
        Console.WriteLine("\nSeaded salvestatud!\n");

        var config = new GameConfiguration
        {
            Name = name,
            BoardWidth = cols,
            BoardHeight = rows,
            WinCondition = win,
            WrapAround = wrap
        };
        
        configRepo.Save(config);

        // Start game with the new configuration
        Console.WriteLine("Alustan mängu uue konfiguratsiooniga...");
        Thread.Sleep(1000);
        
        var controller = new GameController(config, playerTypes.Item1, playerTypes.Item2, gameRepo, configRepo);
        controller.GameLoop();

        Console.WriteLine("Vajuta Enter, et naasta põhimenüüsse...");
        Console.ReadLine();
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