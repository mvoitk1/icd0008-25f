using DAL;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp.HelperFunctions;

public static class DbContextFactory
{
    public static AppDbContext CreateDbContext()
    {
        // IMPORTANT:
        // Do NOT use a global ~/app.db, because it can be shared across branches/solutions and drift from current migrations.
        // Use an app-scoped folder so ConsoleApp starts cleanly without touching legacy user data.
        var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appDataDir = Path.Combine(homeDirectory, ".hyper-connectx", "console");
        Directory.CreateDirectory(appDataDir);

        var dbPath = Path.Combine(appDataDir, "app.db");
        var connectionString = $"Data Source={dbPath}";

        var contextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString, sqliteOptions =>
                sqliteOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .EnableDetailedErrors()
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            // .LogTo(Console.WriteLine)
            .Options;

        var dbContext = new AppDbContext(contextOptions);

        // Minimal diagnostics to understand startup issues without crashing the app.
        Console.WriteLine($"[ConsoleApp] SQLite DB: {dbPath}");
        var pending = dbContext.Database.GetPendingMigrations().ToList();
        if (pending.Count > 0)
        {
            Console.WriteLine($"[ConsoleApp] Applying {pending.Count} pending migration(s): {string.Join(", ", pending)}");
            dbContext.Database.Migrate();
        }

        return dbContext;
    }
}