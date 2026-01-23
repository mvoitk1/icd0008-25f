using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication2.Data;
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
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddRazorPages();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();