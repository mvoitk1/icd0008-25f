namespace DAL;

public static class FileSystemHelpers
{
    private static string EnsureDir(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>
    /// Single shared app data directory used by all entrypoints (ConsoleApp + WebApp).
    /// </summary>
    public static string GetSharedAppDataDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return EnsureDir(Path.Combine(home, ".hyper-connectx"));
    }

    /// <summary>
    /// Exactly one shared JSON root directory for the whole solution.
    /// </summary>
    public static string GetSharedJsonRootDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedAppDataDirectory(), "json"));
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
        return EnsureDir(Path.Combine(GetSharedJsonRootDirectory(), "configs"));
    }

    public static string GetGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedJsonRootDirectory(), "savegames"));
    }

    public static string GetFinishedGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedJsonRootDirectory(), "savegames", "finished"));
    }

    public static string GetInProgressGameDirectory()
    {
        return EnsureDir(Path.Combine(GetSharedJsonRootDirectory(), "savegames", "inprogress"));
    }
}