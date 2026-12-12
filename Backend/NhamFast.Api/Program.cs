using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Data;
using NhamFast.Api.Endpoints;
using NhamFast.Api.Models;
using NhamFast.Api.Services;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}

var connectionString = builder.Configuration.GetConnectionString("NhamFast");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Set ConnectionStrings:NhamFast in appsettings.Local.json or the environment.");
}

builder.Services.AddDbContext<NhamFastDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddIdentityApiEndpoints<User>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<NhamFastDbContext>();

builder.Services.AddAuthorization();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<DeliveryConfirmationCodes>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();
await NhamFastRoles.InitializeAsync(app.Services, builder.Configuration, app.Logger);
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapPost("/api/dev/seed", async (NhamFastDbContext db, CancellationToken cancellationToken) =>
    {
        await DbSeeder.SeedCatalogAsync(db, cancellationToken);
        return Results.Ok(new { message = "Development catalog is ready." });
    }).WithTags("Development tools");
}

app.MapGroup("/api/auth").MapIdentityApi<User>().WithTags("Authentication");
app.MapCatalogEndpoints();
app.MapAccountEndpoints();
app.MapAddressEndpoints();
app.MapOrderEndpoints();
app.MapRestaurantStaffEndpoints();
app.MapRestaurantManagementEndpoints();
app.MapAdminEndpoints();
app.MapCourierEndpoints();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Run();
