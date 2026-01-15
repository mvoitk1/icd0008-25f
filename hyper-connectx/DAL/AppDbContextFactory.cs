using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DAL;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // When invoked via: dotnet ef ... --startup-project WebApp/WebApp.csproj
        // the current directory is the startup-project directory (WebApp/).
        // Use the same relative path as runtime: "Data Source=app.db".
        var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "app.db");

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlite($"Data Source={dbPath}");

        return new AppDbContext(optionsBuilder.Options);
    }
}