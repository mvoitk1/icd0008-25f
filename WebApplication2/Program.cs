using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication2.BookingWizard;
using WebApplication2.Data;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Photography;
using WebApplication2.Domain.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                       throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddRazorPages();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Session-backed UI-only booking draft
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".WebApplication2.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(4);
});
builder.Services.AddScoped<BookingDraftService>();

// Photography domain services + in-memory repositories (built-in DI)
builder.Services.AddSingleton<ClientRepository>();
builder.Services.AddSingleton<BookingRepository>();
builder.Services.AddSingleton<StudioSpaceRepository>();
builder.Services.AddSingleton<EquipmentRepository>();
builder.Services.AddSingleton<AssistantRepository>();
builder.Services.AddSingleton<ShootTypeRepository>();
builder.Services.AddSingleton<BookingAssistantRepository>();
builder.Services.AddSingleton<BookingEquipmentRepository>();

builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<AssistantMatchingService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<BookingService>();

var app = builder.Build();

// Seed Identity roles + required in-memory domain data at startup
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    foreach (var roleName in new[] { "Customer", "Employee" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    // In-memory repositories are used by the UI; seed only if empty.
    // Seed values are deterministic (fixed IDs) so UI dropdowns are stable between runs.
    var now = DateTime.UtcNow;

    var studioSpaces = scope.ServiceProvider.GetRequiredService<StudioSpaceRepository>();
    if (studioSpaces.Count() == 0)
    {
        studioSpaces.Add(new StudioSpace
        {
            Id = 1,
            Name = "Daylight Studio",
            Capacity = 6,
            Attributes = "Supports: Fashion, Daylight shoots. Bright natural light setup.",
            HourlyRate = 65m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        studioSpaces.Add(new StudioSpace
        {
            Id = 2,
            Name = "Blackout Studio",
            Capacity = 4,
            Attributes = "Supports: Corporate, Headshots. Controlled lighting / low ambient light.",
            HourlyRate = 55m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        studioSpaces.Add(new StudioSpace
        {
            Id = 3,
            Name = "Product/Tabletop Area",
            Capacity = 3,
            Attributes = "Supports: Product photography. Tabletop surface and small-product staging.",
            HourlyRate = 35m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    var equipment = scope.ServiceProvider.GetRequiredService<EquipmentRepository>();
    if (equipment.Count() == 0)
    {
        equipment.Add(new Equipment
        {
            Id = 1,
            Name = "Lighting Kit",
            // Repository/entity only has HourlyRate/DayRate; represent per-session pricing as DayRate.
            HourlyRate = 0m,
            DayRate = 40m, // €40 / session
            RequiresTraining = false,
            UsageCount = 0,
            MaintenanceThreshold = null,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        equipment.Add(new Equipment
        {
            Id = 2,
            Name = "Backdrop System",
            HourlyRate = 0m,
            DayRate = 15m, // €15 / session
            RequiresTraining = false,
            UsageCount = 0,
            MaintenanceThreshold = null,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        equipment.Add(new Equipment
        {
            Id = 3,
            Name = "Medium Format Digital Camera",
            HourlyRate = 0m,
            DayRate = 0m,
            RequiresTraining = true, // requires orientation (fee handled by PricingService)
            UsageCount = 0,
            MaintenanceThreshold = null,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        equipment.Add(new Equipment
        {
            Id = 4,
            Name = "Vintage Chair",
            HourlyRate = 0m,
            DayRate = 20m, // fixed €20
            RequiresTraining = false,
            UsageCount = 200,
            MaintenanceThreshold = null,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    var assistants = scope.ServiceProvider.GetRequiredService<AssistantRepository>();
    if (assistants.Count() == 0)
    {
        assistants.Add(new Assistant
        {
            Id = 1,
            Name = "Assistant A",
            HourlyCost = 25m,
            Skills = "Fashion",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        assistants.Add(new Assistant
        {
            Id = 2,
            Name = "Assistant B",
            HourlyCost = 25m,
            Skills = "Product",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    var shootTypes = scope.ServiceProvider.GetRequiredService<ShootTypeRepository>();
    if (shootTypes.Count() == 0)
    {
        shootTypes.Add(new ShootType
        {
            Id = 1,
            Name = "Fashion",
            BaseRate = 0m,
            DefaultDurationMinutes = 60,
            Constraints = null,
            CreatedAt = now,
            UpdatedAt = now
        });
        shootTypes.Add(new ShootType
        {
            Id = 2,
            Name = "Corporate",
            BaseRate = 0m,
            DefaultDurationMinutes = 60,
            Constraints = null,
            CreatedAt = now,
            UpdatedAt = now
        });
        shootTypes.Add(new ShootType
        {
            Id = 3,
            Name = "Product",
            BaseRate = 0m,
            DefaultDurationMinutes = 60,
            Constraints = null,
            CreatedAt = now,
            UpdatedAt = now
        });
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

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();