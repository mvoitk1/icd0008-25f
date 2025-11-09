namespace ConsoleApp.HelperFunctions;

public class InputHelper
{
    public static int AskInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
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

    public static bool AskYesNo(string prompt)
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

    public static string AskNonEmpty(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
            Console.WriteLine("Väärtus ei tohi olla tühi!");
        }
    }

}