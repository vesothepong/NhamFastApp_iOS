using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using NhamFast.Api.Services;
using System.Security.Claims;
using System.Security.Cryptography;

namespace NhamFast.Api.Endpoints;

public static class OrderEndpoints
{
    private static readonly string[] AllowedStatuses =
        ["Accepted", "Preparing", "OutForDelivery", "Delivered", "Cancelled"];

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").RequireAuthorization().WithTags("Orders");

        group.MapPost("", CreateOrder).WithName("CreateOrder");
        group.MapGet("", GetOrders).WithName("GetOrders");
        group.MapGet("/{id:guid}", GetOrder).WithName("GetOrder");
        group.MapPost("/{id:guid}/cancel", CancelOrder).WithName("CancelOrder");

        var dev = app.MapGroup("/api/dev/orders").WithTags("Development order tools")
            .ExcludeFromDescription();
        dev.MapPut("/{id:guid}/status", SetDevelopmentStatus).WithName("SetDevelopmentOrderStatus");

        return app;
    }

    private static async Task<IResult> CreateOrder(CreateOrderRequest request,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        if (request.Items is null || request.Items.Count == 0 || request.Items.Count > 30)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["items"] = ["Add between 1 and 30 menu items."]
            });
        if (request.Items.Any(item => item.Quantity is < 1 or > 20) ||
            request.Items.Select(item => item.MenuItemId).Distinct().Count() != request.Items.Count)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["items"] = ["Each item must be unique and have a quantity from 1 to 20."]
            });
        if (request.Notes?.Length > 2000)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["notes"] = ["Use 2,000 characters or fewer."]
            });

        var address = await db.Addresses.SingleOrDefaultAsync(a =>
            a.Id == request.AddressId && a.UserId == user.Id, cancellationToken);
        if (address is null) return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["addressId"] = ["Choose one of your saved delivery addresses."]
        });

        var ids = request.Items.Select(item => item.MenuItemId).ToArray();
        var menuItems = await db.MenuItems.Include(item => item.Restaurant)
            .Where(item => ids.Contains(item.Id) && item.IsAvailable && item.Restaurant.IsActive)
            .ToListAsync(cancellationToken);
        if (menuItems.Count != request.Items.Count)
            return Results.Conflict(new { message = "One or more dishes are no longer available. Refresh the menu and try again." });

        var restaurantIds = menuItems.Select(item => item.RestaurantId).Distinct().ToArray();
        if (restaurantIds.Length != 1)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["items"] = ["A basket can contain items from only one restaurant."]
            });

        var restaurant = menuItems[0].Restaurant;
        if (!restaurant.IsOpen)
            return Results.Conflict(new { message = "This restaurant is currently closed." });

        var deliveryFee = configuration.GetValue<decimal?>("Pricing:DeliveryFee") ?? 1.00m;
        if (deliveryFee < 0)
            return Results.Problem("The delivery fee configuration is invalid.", statusCode: 500);

        var quantities = request.Items.ToDictionary(item => item.MenuItemId, item => item.Quantity);
        var subtotal = decimal.Round(menuItems.Sum(item => item.Price * quantities[item.Id]), 2);
        var total = decimal.Round(subtotal + deliveryFee, 2);
        var order = new Order
        {
            UserId = user.Id,
            RestaurantId = restaurant.Id,
            AddressId = address.Id,
            DeliveryAddressLabel = address.Label,
            DeliveryRecipientName = address.RecipientName,
            DeliveryPhoneNumber = address.PhoneNumber,
            DeliveryAddressLine = address.AddressLine,
            DeliveryDistrict = address.District,
            DeliveryCity = address.City,
            DeliveryLatitude = address.Latitude,
            DeliveryLongitude = address.Longitude,
            CurrencyCode = "USD",
            OrderNumber = $"NF-{DateTimeOffset.UtcNow:yyMMddHHmm}-{RandomNumberGenerator.GetInt32(0, 10000):D4}",
            Status = "Pending",
            Subtotal = subtotal,
            DeliveryFee = deliveryFee,
            TotalAmount = total,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var item in menuItems)
        {
            var quantity = quantities[item.Id];
            order.OrderItems.Add(new OrderItem
            {
                OrderId = order.Id,
                MenuItemId = item.Id,
                ItemName = item.Name,
                UnitPrice = item.Price,
                Quantity = quantity,
                Subtotal = decimal.Round(item.Price * quantity, 2)
            });
        }

        order.Payment = new Payment
        {
            OrderId = order.Id,
            PaymentMethod = "CashOnDelivery",
            PaymentStatus = "Pending",
            Amount = total,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        order.DeliveryJob = new DeliveryJob
        {
            OrderId = order.Id,
            Status = "AwaitingAssignment",
            CreatedAtUtc = order.CreatedAtUtc
        };
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            ToStatus = order.Status,
            OccurredAtUtc = order.CreatedAtUtc
        });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.Created($"/api/orders/{order.Id}",
            new OrderSummaryDto(order.Id, order.OrderNumber, order.Status, restaurant.Name,
                order.CreatedAtUtc, order.TotalAmount, order.Payment.PaymentMethod,
                order.Payment.PaymentStatus));
    }

    private static async Task<IResult> GetOrders(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var orders = await db.Orders.AsNoTracking().Where(order => order.UserId == user.Id)
            .OrderByDescending(order => order.CreatedAtUtc)
            .Select(order => new OrderSummaryDto(order.Id, order.OrderNumber, order.Status,
                order.Restaurant.Name, order.CreatedAtUtc, order.TotalAmount,
                order.Payment == null ? "CashOnDelivery" : order.Payment.PaymentMethod,
                order.Payment == null ? "Pending" : order.Payment.PaymentStatus))
            .ToListAsync(cancellationToken);
        return Results.Ok(orders);
    }

    private static async Task<IResult> GetOrder(Guid id, ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db,
        DeliveryConfirmationCodes confirmationCodes, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Restaurant)
            .Include(o => o.OrderItems).Include(o => o.Payment)
            .Include(o => o.DeliveryJob).ThenInclude(job => job!.CurrentLocation)
            .SingleOrDefaultAsync(o => o.Id == id && o.UserId == user.Id, cancellationToken);
        return order is null ? Results.NotFound() : Results.Ok(ToDetail(order, confirmationCodes));
    }

    private static async Task<IResult> CancelOrder(Guid id, ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var order = await db.Orders.Include(o => o.Payment)
            .Include(o => o.DeliveryJob)
            .SingleOrDefaultAsync(o => o.Id == id && o.UserId == user.Id, cancellationToken);
        if (order is null) return Results.NotFound();
        if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            return Results.Conflict(new { message = "Only a pending order can be cancelled in the MVP." });

        order.Status = "Cancelled";
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            ActorUserId = user.Id,
            FromStatus = "Pending",
            ToStatus = order.Status,
            Reason = "Cancelled by customer",
            OccurredAtUtc = DateTimeOffset.UtcNow
        });
        if (order.Payment is not null) order.Payment.PaymentStatus = "Cancelled";
        if (order.DeliveryJob is not null) order.DeliveryJob.Status = "Cancelled";
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> SetDevelopmentStatus(Guid id,
        UpdateOrderStatusRequest request, NhamFastDbContext db, IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return Results.NotFound();
        if (!AllowedStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = [$"Choose one of: {string.Join(", ", AllowedStatuses)}."]
            });
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null) return Results.NotFound();
        var previousStatus = order.Status;
        order.Status = AllowedStatuses.Single(status =>
            status.Equals(request.Status, StringComparison.OrdinalIgnoreCase));
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = previousStatus,
            ToStatus = order.Status,
            Reason = "Development status simulation",
            OccurredAtUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { order.Id, order.OrderNumber, order.Status });
    }

    private static OrderDetailDto ToDetail(Order order,
        DeliveryConfirmationCodes confirmationCodes)
    {
        var now = DateTimeOffset.UtcNow;
        var job = order.DeliveryJob;
        var code = order.Status == "OutForDelivery" && job?.ConfirmationCodeProtected is not null &&
            job.ConfirmationCodeExpiresAtUtc > now
            ? confirmationCodes.Reveal(job.ConfirmationCodeProtected)
            : null;
        var location = order.Status == "OutForDelivery" && job?.CurrentLocation is { } current &&
            current.UpdatedAtUtc >= now.AddMinutes(-3)
            ? new CourierLocationDto(current.Latitude, current.Longitude,
                current.AccuracyMeters, current.UpdatedAtUtc)
            : null;
        return new OrderDetailDto(order.Id, order.OrderNumber, order.Status,
            order.Restaurant.Name, order.DeliveryAddressLabel, order.DeliveryAddressLine,
            order.DeliveryDistrict, order.DeliveryCity, order.CreatedAtUtc, order.Subtotal,
            order.DeliveryFee, order.TotalAmount,
            order.Payment?.PaymentMethod ?? "CashOnDelivery",
            order.Payment?.PaymentStatus ?? "Pending", order.Notes,
            order.OrderItems.Select(item => new OrderLineDto(item.Id, item.ItemName,
                item.UnitPrice, item.Quantity, item.Subtotal)).ToArray(), code, location);
    }
}
