using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using System.Security.Claims;

namespace NhamFast.Api.Endpoints;

public static class RestaurantStaffEndpoints
{
    public static IEndpointRouteBuilder MapRestaurantStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var staff = app.MapGroup("/api/staff").RequireAuthorization().WithTags("Restaurant staff");
        staff.MapGet("/restaurants", GetRestaurants).WithName("GetStaffRestaurants");
        staff.MapGet("/orders", GetOrders).WithName("GetRestaurantStaffOrders");
        staff.MapPut("/orders/{id:guid}/status", UpdateOrderStatus)
            .WithName("UpdateRestaurantStaffOrderStatus");

        var development = app.MapGroup("/api/dev/restaurants").WithTags("Development tools")
            .ExcludeFromDescription();
        development.MapPost("/{restaurantId:guid}/staff", AssignDevelopmentStaff)
            .WithName("AssignDevelopmentRestaurantStaff");

        return app;
    }

    private static async Task<IResult> GetRestaurants(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();

        var restaurants = await db.RestaurantStaffMembers.AsNoTracking()
            .Where(member => member.UserId == user.Id && member.IsActive &&
                member.Restaurant.IsActive)
            .OrderBy(member => member.Restaurant.Name)
            .Select(member => new RestaurantStaffRestaurantDto(member.RestaurantId,
                member.Restaurant.Name, member.Restaurant.City, member.Restaurant.District,
                member.Role))
            .ToListAsync(cancellationToken);
        return Results.Ok(restaurants);
    }

    private static async Task<IResult> GetOrders(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();

        var restaurantIds = await db.RestaurantStaffMembers.AsNoTracking()
            .Where(member => member.UserId == user.Id && member.IsActive &&
                member.Restaurant.IsActive)
            .Select(member => member.RestaurantId)
            .ToListAsync(cancellationToken);
        if (restaurantIds.Count == 0) return Results.Ok(Array.Empty<RestaurantOrderDto>());

        var orders = await db.Orders.AsNoTracking()
            .Include(order => order.Restaurant)
            .Include(order => order.User)
            .Include(order => order.OrderItems)
            .Where(order => restaurantIds.Contains(order.RestaurantId) &&
                order.Status != "Delivered" && order.Status != "Cancelled")
            .OrderBy(order => order.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(orders.Select(ToDto).ToArray());
    }

    private static async Task<IResult> UpdateOrderStatus(Guid id, UpdateOrderStatusRequest request,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();

        var order = await db.Orders.Include(candidate => candidate.Payment)
            .Include(candidate => candidate.Restaurant)
            .Include(candidate => candidate.User)
            .Include(candidate => candidate.OrderItems)
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (order is null) return Results.NotFound();

        var isAssigned = await db.RestaurantStaffMembers.AnyAsync(member =>
            member.UserId == user.Id && member.RestaurantId == order.RestaurantId &&
            member.IsActive && member.Restaurant.IsActive, cancellationToken);
        if (!isAssigned) return Results.NotFound();

        var nextStatuses = order.Status switch
        {
            "Pending" => new[] { "Accepted", "Cancelled" },
            "Accepted" => new[] { "Preparing", "Cancelled" },
            // Restaurant staff prepare the order and hand it to dispatch. Courier
            // pickup and delivery completion belong to the courier workflow.
            "Preparing" => new[] { "ReadyForPickup" },
            _ => Array.Empty<string>()
        };
        var nextStatus = nextStatuses.FirstOrDefault(status =>
            status.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        if (nextStatus is null)
            return Results.Conflict(new { message = $"Order status '{order.Status}' cannot change to '{request.Status}'." });

        var previousStatus = order.Status;
        order.Status = nextStatus;
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            ActorUserId = user.Id,
            FromStatus = previousStatus,
            ToStatus = nextStatus,
            Reason = nextStatus == "Cancelled" ? "Cancelled by restaurant" : null,
            OccurredAtUtc = DateTimeOffset.UtcNow
        });
        if (nextStatus == "Cancelled" && order.Payment is not null)
            order.Payment.PaymentStatus = "Cancelled";

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToDto(order));
    }

    private static async Task<IResult> AssignDevelopmentStaff(Guid restaurantId,
        AssignRestaurantStaffRequest request, UserManager<User> users, NhamFastDbContext db,
        IWebHostEnvironment environment, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return Results.NotFound();
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Trim().Length > 320)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = ["Enter the email for an existing account."]
            });

        var restaurantExists = await db.Restaurants.AnyAsync(
            restaurant => restaurant.Id == restaurantId && restaurant.IsActive, cancellationToken);
        if (!restaurantExists) return Results.NotFound();

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive) return Results.NotFound();

        var alreadyAssigned = await db.RestaurantStaffMembers.AnyAsync(member =>
            member.RestaurantId == restaurantId && member.UserId == user.Id, cancellationToken);
        if (!alreadyAssigned)
        {
            db.RestaurantStaffMembers.Add(new RestaurantStaffMember
            {
                RestaurantId = restaurantId,
                UserId = user.Id
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(new { message = "Account is assigned to this restaurant for local development." });
    }

    private static RestaurantOrderDto ToDto(Order order) => new(order.Id, order.OrderNumber,
        order.Status, order.Restaurant.Name, order.User.FullName, order.DeliveryRecipientName,
        order.DeliveryPhoneNumber, order.DeliveryAddressLine, order.DeliveryDistrict,
        order.DeliveryCity, order.CreatedAtUtc, order.Subtotal, order.DeliveryFee,
        order.TotalAmount, order.Notes,
        order.OrderItems.OrderBy(item => item.ItemName).Select(item =>
            new RestaurantOrderItemDto(item.Id, item.ItemName, item.UnitPrice,
                item.Quantity, item.Subtotal)).ToArray());
}
