namespace DAL;

public static class FileSystemHelpers
{
    private const string AppName = "ConnectX";

    public static string GetConfigDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dir = Path.Combine(home, AppName, "configs");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static string GetGameDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dir = Path.Combine(home, AppName, "savegames");
        Directory.CreateDirectory(dir);
        return dir;
    }
}