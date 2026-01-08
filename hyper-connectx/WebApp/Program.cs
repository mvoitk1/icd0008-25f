using BLL;
using DAL;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Add BLL and DAL services
builder.Services.AddScoped<AppDbContext>(sp =>
{
    var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    var dbPath = Path.Combine(homeDirectory, "app.db");
    var connectionString = $"Data Source={dbPath}";
    
    var contextOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite(connectionString)
        .EnableDetailedErrors()
        .EnableSensitiveDataLogging()
        .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
        .Options;
    
    var dbContext = new AppDbContext(contextOptions);
    
    // Ensure database is created and migrated
    dbContext.Database.Migrate();
    
    return dbContext;
});

builder.Services.AddScoped<IRepository<GameConfiguration, string>>(sp =>
    new ConfigRepositoryEF(sp.GetRequiredService<AppDbContext>()));
builder.Services.AddScoped<IRepository<GameState, GameSummary>>(sp =>
    new GameRepositoryEF(sp.GetRequiredService<AppDbContext>()));

builder.Services.AddRazorPages();

var app = builder.Build();

// Ensure default game configuration exists
using (var scope = app.Services.CreateScope())
{
    var configRepo = scope.ServiceProvider.GetRequiredService<IRepository<GameConfiguration, string>>();
    var classic = DefaultGameConfigs.Classic;
    
    var configs = configRepo.List();
    if (configs.All(x => x.Item2 != classic.Name))
    {
        configRepo.Save(classic);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();