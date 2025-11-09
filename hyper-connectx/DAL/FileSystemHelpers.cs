namespace DAL;

public static class FileSystemHelpers
{
    private const string AppName = "ConnectX";

    public static string GetConfigDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var finalDirectory = Path.Combine(home, AppName, "configs");
        Directory.CreateDirectory(finalDirectory);
        return finalDirectory;
    }

    public static string GetGameDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var finalDirectory = Path.Combine(home, AppName, "savegames");
        Directory.CreateDirectory(finalDirectory);
        return finalDirectory;
    }
}