using BLL;
using DAL;

namespace ConsoleApp.MenuActions;

public class EditDeleteConfigsAction
{
    public static string Run(IRepository<GameConfiguration, string> configRepo)
    {
        var configs = configRepo.List();

        if (configs.Count == 0)
        {
            Console.WriteLine("\nSalvestatud mänguvälju pole.");
            Console.WriteLine("Vajuta Enter, et naasta menüüsse...");
            Console.ReadLine();
            return "back";
        }

        while (true)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Salvestatud mänguväljad:");
            Console.ResetColor();

            for (int i = 0; i < configs.Count; i++)
            {
                var (configId, configName) = configs[i];
                Console.WriteLine($"{i + 1}) {configName}");
            }

            Console.WriteLine("\nValikud:");
            Console.WriteLine("  D [number] – kustuta mänguväli");
            Console.WriteLine("  E [number] – muuda mänguvälja nime");
            Console.WriteLine("  Q – tagasi põhimenüüsse");
            Console.Write("\nSisesta valik: ");

            var input = Console.ReadLine()?.Trim().ToLower();
            if (string.IsNullOrEmpty(input)) continue;
            if (input == "q") return "back";

            if (input.StartsWith("d "))
            {
                var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[1], out int deleteIndex)
                    && deleteIndex > 0 && deleteIndex <= configs.Count)
                {
                    var (configId, configName) = configs[deleteIndex - 1];
                    configRepo.Delete(configId);
                    configs.RemoveAt(deleteIndex - 1);
                    Console.WriteLine($"\nMänguväli '{configName}' kustutatud!");
                    Thread.Sleep(1000);
                    continue;
                }

                Console.WriteLine("Vigane sisestus! Näide: D 2");
                Thread.Sleep(1000);
                continue;
            }

            if (input.StartsWith("e "))
            {
                var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[1], out int editIndex)
                    && editIndex > 0 && editIndex <= configs.Count)
                {
                    var (oldFileId, oldFileName) = configs[editIndex - 1];
                    var config = configRepo.Load(oldFileId);

                    Console.WriteLine($"\nMuudad mänguvälja: {config.Name}");
                    Console.Write("Sisesta uus nimi (Enter = jäta samaks): ");
                    var newName = Console.ReadLine();
                    if (!string.IsNullOrWhiteSpace(newName))
                        config.Name = newName.Trim();

                    var newFileName = configRepo.Save(config);
                    configRepo.Delete(oldFileId);

                    configs[editIndex - 1] = (newFileName, config.Name);

                    Console.WriteLine($"Mänguväli '{config.Name}' uuendatud!");
                    Thread.Sleep(1000);
                    continue;
                }

                Console.WriteLine("Vigane sisestus! Näide: E 1");
                Thread.Sleep(1000);
                continue;
            }

            Console.WriteLine("Tundmatu valik! Kasuta D, E või Q.");
            Thread.Sleep(1000);
        }
    }
}
