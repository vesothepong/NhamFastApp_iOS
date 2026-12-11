using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using System.Security.Claims;

namespace NhamFast.Api.Endpoints;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/me").RequireAuthorization().WithTags("Account");

        group.MapGet("", async (ClaimsPrincipal principal, UserManager<User> users,
            NhamFastDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            return user is null || !user.IsActive
                ? Results.Unauthorized()
                : Results.Ok(await ToDto(user, users, db, cancellationToken));
        }).WithName("GetProfile");

        group.MapPut("", async (UpdateProfileRequest request, ClaimsPrincipal principal,
            UserManager<User> users, NhamFastDbContext db,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null || !user.IsActive) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["fullName"] = ["Enter a name up to 150 characters."]
                });

            user.FullName = request.FullName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null : request.PhoneNumber.Trim();
            var result = await users.UpdateAsync(user);
            if (!result.Succeeded)
                return Results.ValidationProblem(result.Errors.ToDictionary(
                    error => error.Code, error => new[] { error.Description }));
            return Results.Ok(await ToDto(user, users, db, cancellationToken));
        }).WithName("UpdateProfile");

        group.MapDelete("", async (ClaimsPrincipal principal, UserManager<User> users,
            NhamFastDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null) return Results.NoContent();

            // Keep order records for business history while removing customer profile data.
            var addresses = await db.Addresses.Where(a => a.UserId == user.Id)
                .ToListAsync(cancellationToken);
            foreach (var address in addresses)
            {
                address.Label = "Deleted";
                address.RecipientName = "Deleted user";
                address.PhoneNumber = string.Empty;
                address.AddressLine = "[removed]";
                address.District = string.Empty;
                address.City = string.Empty;
                address.Latitude = null;
                address.Longitude = null;
                address.IsDefault = false;
            }

            user.FullName = "Deleted user";
            user.Email = $"deleted-{user.Id:N}@invalid.local";
            user.UserName = user.Email;
            user.NormalizedEmail = users.NormalizeEmail(user.Email);
            user.NormalizedUserName = users.NormalizeName(user.UserName);
            user.PhoneNumber = null;
            user.PasswordHash = null;
            user.IsActive = false;
            user.SecurityStamp = Guid.NewGuid().ToString("N");

            var result = await users.UpdateAsync(user);
            if (!result.Succeeded)
                return Results.Problem("The account could not be removed.", statusCode: 500);

            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        }).WithName("DeleteAccount");

        return app;
    }

    private static async Task<ProfileDto> ToDto(User user, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var roles = await users.GetRolesAsync(user);
        var courier = await db.CourierProfiles.AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.UserId == user.Id, cancellationToken);
        return new ProfileDto(user.Id, user.FullName, user.Email, user.PhoneNumber,
            roles.Order(StringComparer.Ordinal).ToArray(), courier?.Status,
            courier?.IsAvailable);
    }
}
