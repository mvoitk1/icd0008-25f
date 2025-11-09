namespace ConsoleApp.MenuActions;

public class HowToPlayAction
{
    public static string Run()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Kuidas mängida ConnectX:");
        Console.ResetColor();
        Console.WriteLine(@"
Eesmärk: Ole esimene mängija, kes ühendab järjest X oma ketast horisontaalselt, vertikaalselt või diagonaalselt.
Käigud: Iga mängija valib kordamööda veeru numbri. Ketas langeb automaatselt alla esimesse tühja kohta.
Erivariandid: Kui 'wrap-around' on lubatud, loetakse vasak ja parem äär ühendatuks.

Naudi mängu ja strateegitse targalt!");
        Console.WriteLine("\nVajuta Enter, et naasta põhimenüüsse...");
        Console.ReadLine();
        return "";
    }
}