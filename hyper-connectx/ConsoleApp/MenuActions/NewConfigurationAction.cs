using BLL;
using ConsoleApp.HelperFunctions;
using DAL;

namespace ConsoleApp.MenuActions;

public class NewConfigurationAction
{
    public static string Run()
    {
        Console.WriteLine("\nMängulaua seadistamine...");
        var cols = InputHelper.AskInt("\nSisesta veergude arv: ", min: 3);
        var rows = InputHelper.AskInt("\nSisesta ridade arv: ", min: 3);
        var win = InputHelper.AskInt("\nSisesta võidu parameeter: ", min: 3);
        var name = InputHelper.AskNonEmpty("\nSisesta mänguvälja nimi: ");

        Console.WriteLine($"\nUus konfiguratsioon:");
        Console.WriteLine($"- Mänguvälja nimi: {name}");
        Console.WriteLine($"- Veerud: {cols}");
        Console.WriteLine($"- Read: {rows}");
        Console.WriteLine($"- Võidutingimus: {win}");
        Console.WriteLine("\nSeaded salvestatud!\n");

        var configRepo = new ConfigRepositoryJson();
        configRepo.Save(new GameConfiguration { Name = name, BoardWidth = cols, BoardHeight = rows, WinCondition = win, WrapAround = false });

        Console.WriteLine("Vajuta Enter, et naasta põhimenüüsse...");
        Console.ReadLine();
        return "";
    }
}