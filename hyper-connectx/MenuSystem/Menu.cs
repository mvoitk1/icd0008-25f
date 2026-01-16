namespace MenuSystem;

public class Menu
{
    private string Title { get; set; } = default!;
    private Dictionary<String, MenuItem> MenuItems { get; set; } = new();

    private EMenuLevel Level { get; set; }

    public void AddMenuItem(string key, string value, Func<string> methodToRun)
    {
        var normKey = key.Trim().ToLower();
        if (MenuItems.ContainsKey(normKey))
        {
            throw new ArgumentException($"Duplicate key: {key}");
        }

        MenuItems[normKey] = new MenuItem() { Key = normKey, Value = value, MethodToRun = methodToRun };
    }

    public Menu(String title, EMenuLevel level)
    {
        Title = title;
        Level = level;

        switch (level)
        {
            case EMenuLevel.Root:
                // AddMenuItem("Q", "Välju programmist", () => "q");
                break;
            case EMenuLevel.First:
                // AddMenuItem("Q", "Välju programmist", () => "q");
                break;
            case EMenuLevel.Deep:
                break;
        }
    }

    public string Run()
    {
        bool menuRunning = true;
        string userChoice = "";

        do
        {
            Console.Clear();
            DisplayMenu();
            Console.Write("Select an option: ");
            var input = Console.ReadLine()?.Trim().ToLower();

            if (string.IsNullOrEmpty(input))
            {
                Console.WriteLine("Invalid input.");
                continue;
            }

            userChoice = input;

            if (userChoice == "q")
            {
                menuRunning = false;
                break;
            }

            if (MenuItems.TryGetValue(userChoice, out var menuItem))
            {
                var result = menuItem.MethodToRun?.Invoke();
                if (result == "q") menuRunning = false;
            }
            else
            {
                Console.WriteLine($"Invalid input: {userChoice}");
            }

            Console.WriteLine();
        }
        while (menuRunning);

        return userChoice;
    }


    public void DisplayMenu()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(Title);
        Console.ResetColor();
        Console.WriteLine("------------------");
        foreach (var item in MenuItems.Values)
        {
            Console.WriteLine(item);
        }
    }
}