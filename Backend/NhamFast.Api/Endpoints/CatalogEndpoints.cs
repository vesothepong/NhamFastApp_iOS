using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;

namespace NhamFast.Api.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Catalog");

        group.MapGet("/restaurants", async (string? q, NhamFastDbContext db,
            IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var query = db.Restaurants.AsNoTracking().Where(r => r.IsActive);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(r =>
    EF.Functions.ILike(r.Name, $"%{term}%") ||
    EF.Functions.ILike(r.Description, $"%{term}%") ||
    EF.Functions.ILike(r.City, $"%{term}%") ||
    r.MenuItems.Any(item =>
        item.IsAvailable &&
        EF.Functions.ILike(item.Name, $"%{term}%")));
            }

            var deliveryFee = configuration.GetValue<decimal?>("Pricing:DeliveryFee") ?? 1.00m;
            var restaurants = await query.OrderBy(r => r.Name)
                .Select(r => new RestaurantSummaryDto(r.Id, r.Name, r.Description,
                    r.City, r.District, r.LogoUrl, r.CoverImageUrl, r.IsOpen, deliveryFee))
                .ToListAsync(cancellationToken);

            return Results.Ok(restaurants);
        }).WithName("GetRestaurants");

        group.MapGet("/restaurants/{id:guid}", async (Guid id, NhamFastDbContext db,
            IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            var restaurant = await db.Restaurants.AsNoTracking()
                .Include(r => r.MenuCategories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder))
                .ThenInclude(c => c.MenuItems.Where(i => i.IsAvailable))
                .SingleOrDefaultAsync(r => r.Id == id && r.IsActive, cancellationToken);

            if (restaurant is null) return Results.NotFound();

            var deliveryFee = configuration.GetValue<decimal?>("Pricing:DeliveryFee") ?? 1.00m;
            var categories = restaurant.MenuCategories.Select(category =>
                new MenuCategoryDto(category.Id, category.Name, category.Description,
                    category.MenuItems.OrderBy(item => item.Name).Select(item =>
                        new MenuItemDto(item.Id, item.RestaurantId, item.MenuCategoryId,
                            item.Name, item.Description, item.Price, item.ImageUrl,
                            item.IsAvailable)).ToArray())).ToArray();

            return Results.Ok(new RestaurantDetailDto(restaurant.Id, restaurant.Name,
                restaurant.Description, restaurant.PhoneNumber, restaurant.AddressLine,
                restaurant.District, restaurant.City, restaurant.LogoUrl,
                restaurant.CoverImageUrl, restaurant.IsOpen, deliveryFee, categories));
        }).WithName("GetRestaurant");

        group.MapGet("/menu-items/{id:guid}", async (Guid id, NhamFastDbContext db,
            CancellationToken cancellationToken) =>
        {
            var item = await db.MenuItems.AsNoTracking()
                .Where(i => i.Id == id && i.IsAvailable && i.Restaurant.IsActive)
                .Select(i => new MenuItemDto(i.Id, i.RestaurantId, i.MenuCategoryId,
                    i.Name, i.Description, i.Price, i.ImageUrl, i.IsAvailable))
                .SingleOrDefaultAsync(cancellationToken);

            return item is null ? Results.NotFound() : Results.Ok(item);
        }).WithName("GetMenuItem");

        return app;
    }
}
