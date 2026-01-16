using DAL;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp.HelperFunctions;

public static class DbContextFactory
{
    public static AppDbContext CreateDbContext()
    {
        var dbPath = FileSystemHelpers.GetSqliteDbPath();
        var connectionString = FileSystemHelpers.GetSqliteConnectionString();

        var contextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString, sqliteOptions =>
                sqliteOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .EnableDetailedErrors()
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(warnings =>
                warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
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