namespace DAL;

public static class FileSystemHelpers
{
    private const string AppName = "ConnectX";

    private static string EnsureDir(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>
    /// Single shared app data directory used by all entrypoints (ConsoleApp + WebApp)
    /// to guarantee one SQLite file and consistent JSON locations.
    /// </summary>
    public static string GetSharedAppDataDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return EnsureDir(Path.Combine(home, ".hyper-connectx"));
    }

    /// <summary>
    /// Absolute path to the single shared SQLite DB file for the whole solution.
    /// </summary>
    public static string GetSqliteDbPath()
    {
        return Path.Combine(GetSharedAppDataDirectory(), "app.db");
    }

    /// <summary>
    /// SQLite connection string for the single shared DB file.
    /// </summary>
    public static string GetSqliteConnectionString()
    {
        return $"Data Source={GetSqliteDbPath()}";
    }

    public static string GetConfigDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedAppDataDirectory(), "configs"));
    }

    public static string GetGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedAppDataDirectory(), "savegames"));
    }

    public static string GetFinishedGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedAppDataDirectory(), "savegames", "finished"));
    }

    public static string GetInProgressGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedAppDataDirectory(), "savegames", "inprogress"));
    }
}