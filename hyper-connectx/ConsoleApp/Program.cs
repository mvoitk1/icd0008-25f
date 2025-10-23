using BLL;
using DAL;
using ConsoleApp;

var configRepo = new ConfigRepositoryJson();
var gameRepo = new GameRepositoryJson();

while (true)
{
    Console.Clear();
    Console.WriteLine("=== CONNECT X MENU ===");
    Console.WriteLine("1. Uus konfiguratsioon");
    Console.WriteLine("2. Näita konfiguratsioone");
    Console.WriteLine("3. Kustuta konfiguratsioon");
    Console.WriteLine("4. Alusta uut mängu");
    Console.WriteLine("5. Lae salvestatud mäng");
    Console.WriteLine("6. Kustuta salvestus");
    Console.WriteLine("Q. Välju");
    Console.Write("> ");
    var choice = Console.ReadLine()?.Trim().ToUpperInvariant();

    switch (choice)
    {
        case "1":
            var conf = new GameConfiguration();
            Console.Write("Nimi: "); conf.Name = Console.ReadLine() ?? "Uus";
            Console.Write("Laius: "); int.TryParse(Console.ReadLine(), out var w); conf.BoardWidth = w;
            Console.Write("Kõrgus: "); int.TryParse(Console.ReadLine(), out var h); conf.BoardHeight = h;
            Console.Write("Võidutingimus: "); int.TryParse(Console.ReadLine(), out var win); conf.WinCondition = win;
            configRepo.Save(conf);
            Console.WriteLine("✅ Konfiguratsioon salvestatud!");
            Console.ReadKey();
            break;

        case "2":
            var list = configRepo.List();
            Console.WriteLine(list.Any() ? "\nSalvestatud konfiguratsioonid:" : "\nKonfiguratsioone pole.");
            list.ForEach(x => Console.WriteLine($"- {x}"));
            Console.ReadKey();
            break;

        case "3":
            var confs = configRepo.List();
            if (!confs.Any()) { Console.WriteLine("Pole midagi kustutada."); Console.ReadKey(); break; }
            Console.WriteLine("Sisesta kustutatava nimi:");
            confs.ForEach(x => Console.WriteLine($"- {x}"));
            var del = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(del)) configRepo.Delete(del);
            Console.WriteLine("Kustutatud.");
            Console.ReadKey();
            break;

        case "4":
            var all = configRepo.List();
            if (!all.Any()) { Console.WriteLine("Pole ühtegi konfiguratsiooni!"); Console.ReadKey(); break; }
            Console.WriteLine("Vali konfiguratsioon:");
            for (int i = 0; i < all.Count; i++) Console.WriteLine($"{i + 1}. {all[i]}");
            int.TryParse(Console.ReadLine(), out var sel);
            var config = configRepo.Load(all[Math.Max(sel - 1, 0)]);
            Console.Write("Mängija 1: "); var p1 = Console.ReadLine() ?? "Player 1";
            Console.Write("Mängija 2: "); var p2 = Console.ReadLine() ?? "Player 2";
            new GameController(config, p1, p2).GameLoop();
            break;

        case "5":
            var saves = gameRepo.List();
            if (!saves.Any()) { Console.WriteLine("Pole ühtegi salvestust."); Console.ReadKey(); break; }
            Console.WriteLine("Vali salvestus:");
            for (int i = 0; i < saves.Count; i++) Console.WriteLine($"{i + 1}. {saves[i]}");
            int.TryParse(Console.ReadLine(), out var s);
            var loaded = gameRepo.Load(saves[Math.Max(s - 1, 0)]);
            new GameController(loaded).GameLoop();
            break;

        case "6":
            var saveList = gameRepo.List();
            if (!saveList.Any()) { Console.WriteLine("Pole midagi kustutada."); Console.ReadKey(); break; }
            Console.WriteLine("Sisesta kustutatava salvestuse nimi:");
            saveList.ForEach(x => Console.WriteLine($"- {x}"));
            var delSave = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(delSave)) gameRepo.Delete(delSave);
            Console.WriteLine("Salvestus kustutatud.");
            Console.ReadKey();
            break;

        case "Q":
            return;
    }
}
