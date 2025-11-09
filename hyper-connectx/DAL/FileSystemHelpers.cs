namespace DAL;

public static class FileSystemHelpers
{
    private const string AppName = "ConnectX";
    
    private static string EnsureDir(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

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
    
    public static string GetFinishedGameDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var finalDirectory = Path.Combine(home, AppName, "savegames", "finished");
        Directory.CreateDirectory(finalDirectory);
        return finalDirectory;
    }

    public static string GetInProgressGameDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var finalDirectory = Path.Combine(home, AppName, "savegames", "inprogress");
        Directory.CreateDirectory(finalDirectory);
        return finalDirectory;
    }
}