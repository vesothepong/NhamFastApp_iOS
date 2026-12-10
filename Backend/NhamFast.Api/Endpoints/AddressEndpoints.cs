using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using System.Security.Claims;

namespace NhamFast.Api.Endpoints;

public static class AddressEndpoints
{
    public static IEndpointRouteBuilder MapAddressEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/addresses").RequireAuthorization().WithTags("Addresses");

        group.MapGet("", async (ClaimsPrincipal principal, UserManager<User> users,
            NhamFastDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null || !user.IsActive) return Results.Unauthorized();
            var addresses = await db.Addresses.AsNoTracking().Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Label)
                .Select(a => new AddressDto(a.Id, a.Label, a.RecipientName, a.PhoneNumber,
                    a.AddressLine, a.District, a.City, a.Latitude, a.Longitude, a.IsDefault))
                .ToListAsync(cancellationToken);
            return Results.Ok(addresses);
        }).WithName("GetAddresses");

        group.MapPost("", async (AddressRequest request, ClaimsPrincipal principal,
            UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null || !user.IsActive) return Results.Unauthorized();
            var error = Validate(request);
            if (error is not null) return Results.ValidationProblem(error);

            if (request.IsDefault)
                await db.Addresses.Where(a => a.UserId == user.Id && a.IsDefault)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.IsDefault, false),
                        cancellationToken);

            var address = ToEntity(request, user.Id);
            db.Addresses.Add(address);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/api/addresses/{address.Id}", ToDto(address));
        }).WithName("CreateAddress");

        group.MapPut("/{id:guid}", async (Guid id, AddressRequest request,
            ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
            CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null || !user.IsActive) return Results.Unauthorized();
            var error = Validate(request);
            if (error is not null) return Results.ValidationProblem(error);
            var address = await db.Addresses.SingleOrDefaultAsync(a => a.Id == id && a.UserId == user.Id,
                cancellationToken);
            if (address is null) return Results.NotFound();

            var isUsedByOrder = await db.Orders.AnyAsync(o => o.AddressId == id, cancellationToken);
            if (isUsedByOrder)
                return Results.Conflict(new { message = "This address is linked to an order and cannot be changed." });

            if (request.IsDefault)
                await db.Addresses.Where(a => a.UserId == user.Id && a.IsDefault && a.Id != id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.IsDefault, false),
                        cancellationToken);

            address.Label = request.Label.Trim();
            address.RecipientName = request.RecipientName.Trim();
            address.PhoneNumber = request.PhoneNumber.Trim();
            address.AddressLine = request.AddressLine.Trim();
            address.District = request.District.Trim();
            address.City = request.City.Trim();
            address.Latitude = request.Latitude;
            address.Longitude = request.Longitude;
            address.IsDefault = request.IsDefault;
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToDto(address));
        }).WithName("UpdateAddress");

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal principal,
            UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user is null || !user.IsActive) return Results.Unauthorized();
            var address = await db.Addresses.SingleOrDefaultAsync(a => a.Id == id && a.UserId == user.Id,
                cancellationToken);
            if (address is null) return Results.NotFound();

            var isUsedByOrder = await db.Orders.AnyAsync(o => o.AddressId == id, cancellationToken);
            if (isUsedByOrder)
                return Results.Conflict(new { message = "This address is linked to an order and cannot be deleted." });

            db.Addresses.Remove(address);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        }).WithName("DeleteAddress");

        return app;
    }

    private static Dictionary<string, string[]>? Validate(AddressRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        void Require(string field, string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) errors[field] = ["This field is required."];
            else if (value.Trim().Length > max) errors[field] = [$"Use {max} characters or fewer."];
        }
        Require("label", request.Label, 50);
        Require("recipientName", request.RecipientName, 150);
        Require("phoneNumber", request.PhoneNumber, 30);
        Require("addressLine", request.AddressLine, 300);
        Require("district", request.District, 100);
        Require("city", request.City, 100);
        return errors.Count == 0 ? null : errors;
    }

    private static Address ToEntity(AddressRequest request, Guid userId) => new()
    {
        UserId = userId, Label = request.Label.Trim(), RecipientName = request.RecipientName.Trim(),
        PhoneNumber = request.PhoneNumber.Trim(), AddressLine = request.AddressLine.Trim(),
        District = request.District.Trim(), City = request.City.Trim(),
        Latitude = request.Latitude, Longitude = request.Longitude, IsDefault = request.IsDefault
    };

    private static AddressDto ToDto(Address address) => new(address.Id, address.Label,
        address.RecipientName, address.PhoneNumber, address.AddressLine, address.District,
        address.City, address.Latitude, address.Longitude, address.IsDefault);
}
