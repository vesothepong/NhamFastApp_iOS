using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NhamFast.Api.Models;

namespace NhamFast.Api.Data;

public static class NhamFastRoles
{
    public const string PlatformAdmin = "PlatformAdmin";
    public const string Courier = "NhamFastCourier";

    public static async Task InitializeAsync(IServiceProvider services,
        IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var roleName in new[] { PlatformAdmin, Courier })
        {
            if (await roleManager.RoleExistsAsync(roleName)) continue;
            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create role {roleName}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        var adminEmail = configuration["BootstrapAdmin:Email"]?.Trim();
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            logger.LogWarning("BootstrapAdmin:Email is not configured; no platform administrator is assigned.");
            return;
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin is null || !admin.IsActive)
        {
            logger.LogWarning("The configured bootstrap administrator account {Email} does not exist or is inactive.", adminEmail);
            return;
        }

        if (await users.IsInRoleAsync(admin, PlatformAdmin)) return;
        var assignment = await users.AddToRoleAsync(admin, PlatformAdmin);
        if (!assignment.Succeeded)
            throw new InvalidOperationException(
                $"Could not assign the platform administrator role: {string.Join("; ", assignment.Errors.Select(error => error.Description))}");
    }
}
