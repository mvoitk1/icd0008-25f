using DAL;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp.HelperFunctions;

public static class DbContextFactory
{
    public static AppDbContext CreateDbContext()
    {
        var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dbPath = Path.Combine(homeDirectory, "app.db");

        var connectionString = $"Data Source={dbPath}";

        var contextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .EnableDetailedErrors()
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            // .LogTo(Console.WriteLine)
            .Options;

        var dbContext = new AppDbContext(contextOptions);

        dbContext.Database.Migrate();

        return dbContext;
    }
}