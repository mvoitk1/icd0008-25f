using BLL;
using DAL;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

var provider =
    (Environment.GetEnvironmentVariable("HX_PERSISTENCE_PROVIDER")?.Trim()
     ?? builder.Configuration["Persistence:Provider"]?.Trim()
     ?? "JSON");

Console.WriteLine($"[Startup] Persistence provider: {provider}");
Console.WriteLine($"[Startup] JSON root: {FileSystemHelpers.GetSharedJsonRootDirectory()}");

if (provider.Equals("EF", StringComparison.OrdinalIgnoreCase))
{
    // Single source of truth: resolve the SQLite path via DAL shared helper
    // so ConsoleApp and WebApp always use the same file.
    var sqliteConnectionString = FileSystemHelpers.GetSqliteConnectionString();

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(sqliteConnectionString, sqliteOptions =>
                sqliteOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
            .EnableDetailedErrors(builder.Environment.IsDevelopment())
            .LogTo(Console.WriteLine, LogLevel.Information)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

    builder.Services.AddScoped<IRepository<GameConfiguration, string>, ConfigRepositoryEF>();
    builder.Services.AddScoped<IRepository<GameState, GameSummary>, GameRepositoryEF>();
}
else if (provider.Equals("JSON", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IRepository<GameConfiguration, string>, ConfigRepositoryJson>();
    builder.Services.AddScoped<IRepository<GameState, GameSummary>, GameRepositoryJson>();
}
else
{
    throw new InvalidOperationException($"Unknown Persistence:Provider '{provider}'. Expected EF or JSON.");
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (provider.Equals("EF", StringComparison.OrdinalIgnoreCase))
    {
        // Ensure the SQLite schema exists (creates/updates tables like GameConfigurations).
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }

    // Ensure at least one "classic" configuration exists (like ConsoleApp).
    var configRepo = scope.ServiceProvider.GetRequiredService<IRepository<GameConfiguration, string>>();
    var classic = DefaultGameConfigs.Classic;

    // check by name or ID, both are ok
    var configs = configRepo.List();
    if (configs.All(x => x.Item2 != classic.Name))
    {
        configRepo.Save(classic);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
