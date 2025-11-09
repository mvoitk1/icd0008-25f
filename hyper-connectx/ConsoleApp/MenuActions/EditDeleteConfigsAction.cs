using DAL;

namespace ConsoleApp.MenuActions;

public class EditDeleteConfigsAction
{
    public static string Run()
    {
        var configRepo = new ConfigRepositoryJson();
        var configs = configRepo.List();

        if (configs.Count == 0)
        {
            Console.WriteLine("Salvestatud mänguvälju pole.");
            Console.WriteLine("Vajuta Enter, et naasta menüüsse...");
            Console.ReadLine();
            return "";
        }

        while (true)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("🎮 Salvestatud mänguväljad:");
            Console.ResetColor();

            for (int i = 0; i < configs.Count; i++)
            {
                Console.WriteLine($"{i + 1}) {configs[i]}");
            }

            Console.WriteLine("\nD) Kustuta mänguväli");
            Console.WriteLine("E) Muuda mänguvälja nime");
            Console.WriteLine("Q) Tagasi põhimenüüsse");
            Console.Write("\nVali tegevus: ");

            var input = Console.ReadLine()?.Trim().ToLower();
            if (input == "q") break;

            switch (input)
            {
                case "d":
                {
                    Console.Write("Sisesta kustutatava mänguvälja number: ");
                    if (int.TryParse(Console.ReadLine(), out int deleteIndex) &&
                        deleteIndex > 0 && deleteIndex <= configs.Count)
                    {
                        var name = configs[deleteIndex - 1];
                        configRepo.Delete(name);
                        configs.RemoveAt(deleteIndex - 1);
                        Console.WriteLine($"\nMänguväli '{name}' kustutatud!");
                    }
                    else
                    {
                        Console.WriteLine("Vigane number!");
                    }
                    Thread.Sleep(1000);
                    break;
                }

                case "e":
                {
                    Console.Write("Sisesta muudetava mänguvälja number: ");
                    if (int.TryParse(Console.ReadLine(), out int editIndex) &&
                        editIndex > 0 && editIndex <= configs.Count)
                    {
                        var name = configs[editIndex - 1];
                        var config = configRepo.Load(name);

                        Console.WriteLine($"\nMuudad mänguvälja: {config.Name}");
                        Console.Write("Sisesta uus nimi (Enter = jäta samaks): ");
                        var newName = Console.ReadLine();
                        if (!string.IsNullOrWhiteSpace(newName))
                            config.Name = newName.Trim();

                        configRepo.Save(config);
                        configs[editIndex - 1] = config.Name;

                        Console.WriteLine($"Mänguväli '{config.Name}' uuendatud!");
                    }
                    else
                    {
                        Console.WriteLine("Vigane number!");
                    }
                    Thread.Sleep(1000);
                    break;
                }

                default:
                    Console.WriteLine("Tundmatu valik, proovi uuesti.");
                    Thread.Sleep(1000);
                    break;
            }
        }

        return "";
    }
}
