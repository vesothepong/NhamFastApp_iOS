using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using System.Security.Claims;

namespace NhamFast.Api.Endpoints;

public static class RestaurantManagementEndpoints
{
    public static IEndpointRouteBuilder MapRestaurantManagementEndpoints(
        this IEndpointRouteBuilder app)
    {
        var manager = app.MapGroup("/api/manager").RequireAuthorization()
            .WithTags("Restaurant management");
        manager.MapGet("/restaurants", GetRestaurants).WithName("GetManagedRestaurants");
        manager.MapGet("/restaurants/{restaurantId:guid}/catalog", GetCatalog)
            .WithName("GetManagedRestaurantCatalog");
        manager.MapPut("/restaurants/{restaurantId:guid}/availability", SetAvailability)
            .WithName("SetManagedRestaurantAvailability");
        manager.MapPost("/restaurants/{restaurantId:guid}/categories", CreateCategory)
            .WithName("CreateMenuCategory");
        manager.MapPut("/restaurants/{restaurantId:guid}/categories/{categoryId:guid}", UpdateCategory)
            .WithName("UpdateMenuCategory");
        manager.MapDelete("/restaurants/{restaurantId:guid}/categories/{categoryId:guid}", DeleteCategory)
            .WithName("ArchiveMenuCategory");
        manager.MapPost("/restaurants/{restaurantId:guid}/categories/{categoryId:guid}/items", CreateItem)
            .WithName("CreateMenuItem");
        manager.MapPut("/restaurants/{restaurantId:guid}/items/{itemId:guid}", UpdateItem)
            .WithName("UpdateMenuItem");
        manager.MapDelete("/restaurants/{restaurantId:guid}/items/{itemId:guid}", ArchiveItem)
            .WithName("ArchiveMenuItem");
        return app;
    }

    private static async Task<IResult> GetRestaurants(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var restaurants = await db.RestaurantStaffMembers.AsNoTracking()
            .Where(member => member.UserId == user.Id && member.IsActive &&
                member.Role == "Manager" && member.Restaurant.IsActive)
            .OrderBy(member => member.Restaurant.Name)
            .Select(member => new RestaurantStaffRestaurantDto(member.RestaurantId,
                member.Restaurant.Name, member.Restaurant.City,
                member.Restaurant.District, member.Role))
            .ToListAsync(cancellationToken);
        return Results.Ok(restaurants);
    }

    private static async Task<IResult> GetCatalog(Guid restaurantId,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var restaurant = await db.Restaurants.AsNoTracking()
            .Include(item => item.MenuCategories).ThenInclude(category => category.MenuItems)
            .SingleOrDefaultAsync(item => item.Id == restaurantId, cancellationToken);
        if (restaurant is null) return Results.NotFound();
        return Results.Ok(ToCatalog(restaurant));
    }

    private static async Task<IResult> SetAvailability(Guid restaurantId,
        SetRestaurantAvailabilityRequest request, ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var restaurant = await db.Restaurants.SingleOrDefaultAsync(
            item => item.Id == restaurantId && item.IsActive, cancellationToken);
        if (restaurant is null) return Results.NotFound();
        restaurant.IsOpen = request.IsOpen;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { restaurant.Id, restaurant.IsOpen });
    }

    private static async Task<IResult> CreateCategory(Guid restaurantId,
        MenuCategoryRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var validation = ValidateCategory(request);
        if (validation is not null) return validation;
        var name = request.Name.Trim();
        if (await db.MenuCategories.AnyAsync(category => category.RestaurantId == restaurantId &&
                category.Name.ToLower() == name.ToLower(), cancellationToken))
            return Results.Conflict(new { message = "A menu category with that name already exists." });
        var category = new MenuCategory
        {
            RestaurantId = restaurantId,
            Name = name,
            Description = CleanOptional(request.Description),
            DisplayOrder = request.DisplayOrder
        };
        db.MenuCategories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/manager/restaurants/{restaurantId}/catalog",
            new ManagedMenuCategoryDto(category.Id, category.Name, category.Description,
                category.DisplayOrder, category.IsActive, Array.Empty<ManagedMenuItemDto>()));
    }

    private static async Task<IResult> UpdateCategory(Guid restaurantId, Guid categoryId,
        MenuCategoryRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var validation = ValidateCategory(request);
        if (validation is not null) return validation;
        var category = await db.MenuCategories.SingleOrDefaultAsync(item =>
            item.Id == categoryId && item.RestaurantId == restaurantId, cancellationToken);
        if (category is null) return Results.NotFound();
        var name = request.Name.Trim();
        if (await db.MenuCategories.AnyAsync(item => item.RestaurantId == restaurantId &&
                item.Id != categoryId && item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Results.Conflict(new { message = "A menu category with that name already exists." });
        category.Name = name;
        category.Description = CleanOptional(request.Description);
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = true;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ManagedMenuCategoryDto(category.Id, category.Name,
            category.Description, category.DisplayOrder, category.IsActive,
            Array.Empty<ManagedMenuItemDto>()));
    }

    private static async Task<IResult> DeleteCategory(Guid restaurantId, Guid categoryId,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var category = await db.MenuCategories.Include(item => item.MenuItems)
            .SingleOrDefaultAsync(item => item.Id == categoryId &&
                item.RestaurantId == restaurantId, cancellationToken);
        if (category is null) return Results.NotFound();
        category.IsActive = false;
        foreach (var menuItem in category.MenuItems) menuItem.IsAvailable = false;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateItem(Guid restaurantId, Guid categoryId,
        MenuItemRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var validation = ValidateMenuItem(request);
        if (validation is not null) return validation;
        var category = await db.MenuCategories.SingleOrDefaultAsync(item =>
            item.Id == categoryId && item.RestaurantId == restaurantId && item.IsActive,
            cancellationToken);
        if (category is null) return Results.NotFound();
        var name = request.Name.Trim();
        if (await db.MenuItems.AnyAsync(item => item.RestaurantId == restaurantId &&
                item.MenuCategoryId == categoryId && item.Name.ToLower() == name.ToLower(),
                cancellationToken))
            return Results.Conflict(new { message = "A dish with that name already exists in this category." });
        var menuItem = new MenuItem
        {
            RestaurantId = restaurantId,
            MenuCategoryId = categoryId,
            Name = name,
            Description = CleanOptional(request.Description),
            Price = decimal.Round(request.Price, 2),
            ImageUrl = CleanOptional(request.ImageUrl),
            IsAvailable = request.IsAvailable
        };
        db.MenuItems.Add(menuItem);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/manager/restaurants/{restaurantId}/catalog",
            ToDto(menuItem));
    }

    private static async Task<IResult> UpdateItem(Guid restaurantId, Guid itemId,
        MenuItemRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var validation = ValidateMenuItem(request);
        if (validation is not null) return validation;
        var menuItem = await db.MenuItems.SingleOrDefaultAsync(item =>
            item.Id == itemId && item.RestaurantId == restaurantId, cancellationToken);
        if (menuItem is null) return Results.NotFound();
        if (request.IsAvailable && !await db.MenuCategories.AnyAsync(category =>
                category.Id == menuItem.MenuCategoryId && category.RestaurantId == restaurantId &&
                category.IsActive, cancellationToken))
            return Results.Conflict(new { message = "Restore this dish's category before making the dish available." });
        var name = request.Name.Trim();
        if (await db.MenuItems.AnyAsync(item => item.RestaurantId == restaurantId &&
                item.MenuCategoryId == menuItem.MenuCategoryId && item.Id != itemId &&
                item.Name.ToLower() == name.ToLower(), cancellationToken))
            return Results.Conflict(new { message = "A dish with that name already exists in this category." });
        menuItem.Name = name;
        menuItem.Description = CleanOptional(request.Description);
        menuItem.Price = decimal.Round(request.Price, 2);
        menuItem.ImageUrl = CleanOptional(request.ImageUrl);
        menuItem.IsAvailable = request.IsAvailable;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToDto(menuItem));
    }

    private static async Task<IResult> ArchiveItem(Guid restaurantId, Guid itemId,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (!await IsManager(db, restaurantId, user.Id, cancellationToken))
            return Results.NotFound();
        var menuItem = await db.MenuItems.SingleOrDefaultAsync(item =>
            item.Id == itemId && item.RestaurantId == restaurantId, cancellationToken);
        if (menuItem is null) return Results.NotFound();
        menuItem.IsAvailable = false;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<bool> IsManager(NhamFastDbContext db,
        Guid restaurantId, Guid userId, CancellationToken cancellationToken) =>
        await db.RestaurantStaffMembers.AnyAsync(member => member.RestaurantId == restaurantId &&
            member.UserId == userId && member.Role == "Manager" && member.IsActive &&
            member.Restaurant.IsActive, cancellationToken);

    private static IResult? ValidateCategory(MenuCategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = ["Enter a category name up to 100 characters."]
            });
        if (request.Description?.Length > 1000)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = ["Use 1,000 characters or fewer."]
            });
        if (request.DisplayOrder is < 0 or > 1000)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["displayOrder"] = ["Choose a display order from 0 to 1,000."]
            });
        return null;
    }

    private static IResult? ValidateMenuItem(MenuItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = ["Enter a dish name up to 200 characters."]
            });
        if (request.Description?.Length > 2000)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = ["Use 2,000 characters or fewer."]
            });
        if (request.Price is < 0 or > 999_999.99m)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["price"] = ["Enter a price from $0.00 to $999,999.99."]
            });
        var imageUrl = request.ImageUrl?.Trim();
        if (imageUrl?.Length > 2048 || (!string.IsNullOrEmpty(imageUrl) &&
                (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["imageUrl"] = ["Use a secure HTTPS image link up to 2,048 characters, or leave it blank."]
            });
        return null;
    }

    private static string? CleanOptional(string? value)
    {
        var cleaned = value?.Trim();
        return string.IsNullOrEmpty(cleaned) ? null : cleaned;
    }

    private static ManagedMenuItemDto ToDto(MenuItem item) => new(item.Id,
        item.Name, item.Description, item.Price, item.ImageUrl, item.IsAvailable);

    private static ManagedRestaurantCatalogDto ToCatalog(Restaurant restaurant) =>
        new(restaurant.Id, restaurant.Name, restaurant.IsOpen,
            restaurant.MenuCategories.OrderBy(category => category.DisplayOrder)
                .ThenBy(category => category.Name)
                .Select(category => new ManagedMenuCategoryDto(category.Id, category.Name,
                    category.Description, category.DisplayOrder, category.IsActive,
                    category.MenuItems.OrderBy(item => item.Name).Select(ToDto).ToArray()))
                .ToArray());
}
