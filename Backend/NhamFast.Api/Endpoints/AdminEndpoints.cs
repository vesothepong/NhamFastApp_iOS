using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using NhamFast.Api.Services;
using System.Security.Claims;
using System.Data;

namespace NhamFast.Api.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin")
            .RequireAuthorization(policy => policy.RequireRole(NhamFastRoles.PlatformAdmin))
            .WithTags("Platform administration");

        admin.MapPost("/restaurants/{restaurantId:guid}/staff", AssignRestaurantMember)
            .WithName("AssignRestaurantMember");
        admin.MapGet("/couriers", GetCouriers).WithName("GetCourierApplications");
        admin.MapPut("/couriers/{userId:guid}/status", UpdateCourierStatus)
            .WithName("UpdateCourierStatus");
        admin.MapGet("/dispatch", GetDispatchBoard).WithName("GetDispatchBoard");
        admin.MapPost("/delivery-jobs/{deliveryJobId:guid}/assign", AssignDeliveryJob)
            .WithName("AssignDeliveryJob");
        return app;
    }

    private static async Task<IResult> AssignRestaurantMember(Guid restaurantId,
        AssignRestaurantMemberRequest request, ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim();
        var role = request.Role?.Trim();
        if (string.IsNullOrWhiteSpace(email) || email.Length > 320)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = ["Enter the email for an existing account."]
            });
        if (role is not ("Manager" or "Staff"))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["role"] = ["Choose Manager or Staff."]
            });

        var restaurant = await db.Restaurants.SingleOrDefaultAsync(item =>
            item.Id == restaurantId && item.IsActive, cancellationToken);
        if (restaurant is null) return Results.NotFound();
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive) return Results.NotFound();
        var admin = await users.GetUserAsync(principal);
        if (admin is null || !admin.IsActive) return Results.Unauthorized();

        var member = await db.RestaurantStaffMembers.SingleOrDefaultAsync(item =>
            item.RestaurantId == restaurantId && item.UserId == user.Id, cancellationToken);
        if (member is null)
        {
            member = new RestaurantStaffMember
            {
                RestaurantId = restaurantId,
                UserId = user.Id,
                Role = role,
                AssignedByUserId = admin.Id
            };
            db.RestaurantStaffMembers.Add(member);
        }
        else
        {
            member.Role = role;
            member.AssignedByUserId = admin.Id;
            member.IsActive = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { message = $"{user.FullName} is now assigned as restaurant {role}.", restaurant.Name });
    }

    private static async Task<IResult> GetCouriers(NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var couriers = await db.CourierProfiles.AsNoTracking()
            .Include(profile => profile.User)
            .OrderBy(profile => profile.Status)
            .ThenBy(profile => profile.User.FullName)
            .Select(profile => new AdminCourierProfileDto(profile.UserId,
                profile.User.FullName, profile.User.Email, profile.Status,
                profile.VehicleType, profile.VehiclePlate, profile.IsAvailable,
                profile.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Results.Ok(couriers);
    }

    private static async Task<IResult> UpdateCourierStatus(Guid userId,
        UpdateCourierStatusRequest request, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var status = request.Status?.Trim();
        if (status is not ("Active" or "Suspended"))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["Choose Active or Suspended."]
            });

        var profile = await db.CourierProfiles.SingleOrDefaultAsync(item =>
            item.UserId == userId, cancellationToken);
        if (profile is null) return Results.NotFound();
        if (status == "Suspended" && await db.CourierAssignments.AnyAsync(assignment =>
                assignment.CourierUserId == userId &&
                (assignment.Status == "Offered" || assignment.Status == "Accepted"),
                cancellationToken))
            return Results.Conflict(new { message = "Reassign the courier's active delivery before suspending this account." });

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive) return Results.NotFound();
        profile.Status = status;
        profile.IsAvailable = false;
        if (status == "Active")
        {
            profile.ApprovedAtUtc ??= DateTimeOffset.UtcNow;
            if (!await users.IsInRoleAsync(user, NhamFastRoles.Courier))
            {
                var result = await users.AddToRoleAsync(user, NhamFastRoles.Courier);
                if (!result.Succeeded)
                    return Results.Problem("Courier access could not be enabled.", statusCode: 500);
            }
        }
        else if (await users.IsInRoleAsync(user, NhamFastRoles.Courier))
        {
            var result = await users.RemoveFromRoleAsync(user, NhamFastRoles.Courier);
            if (!result.Succeeded)
                return Results.Problem("Courier access could not be suspended.", statusCode: 500);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new AdminCourierProfileDto(profile.UserId, user.FullName,
            user.Email, profile.Status, profile.VehicleType, profile.VehiclePlate,
            profile.IsAvailable, profile.CreatedAtUtc));
    }

    private static async Task<IResult> GetDispatchBoard(NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var readyOrders = await db.DeliveryJobs.AsNoTracking()
            .Include(job => job.Order).ThenInclude(order => order.Restaurant)
            .Where(job => job.Status == "AwaitingAssignment" &&
                job.Order.Status == "ReadyForPickup")
            .OrderBy(job => job.CreatedAtUtc)
            .Select(job => new AdminDispatchOrderDto(job.Id, job.OrderId,
                job.Order.OrderNumber, job.Order.Restaurant.Name,
                job.Order.DeliveryRecipientName, job.Order.DeliveryPhoneNumber,
                job.Order.DeliveryAddressLine, job.Order.DeliveryDistrict,
                job.Order.DeliveryCity, job.Order.DeliveryLatitude,
                job.Order.DeliveryLongitude, job.Order.TotalAmount,
                job.Order.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var couriers = await db.CourierProfiles.AsNoTracking()
            .Where(profile => profile.Status == "Active" && profile.IsAvailable)
            .OrderBy(profile => profile.User.FullName)
            .Select(profile => new AdminCourierDto(profile.UserId,
                profile.User.FullName, profile.User.Email, profile.Status,
                profile.IsAvailable))
            .ToListAsync(cancellationToken);
        return Results.Ok(new AdminDispatchBoardDto(readyOrders, couriers));
    }

    private static async Task<IResult> AssignDeliveryJob(Guid deliveryJobId,
        AssignCourierRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var admin = await users.GetUserAsync(principal);
        if (admin is null || !admin.IsActive) return Results.Unauthorized();
        var job = await db.DeliveryJobs.Include(item => item.Order)
            .SingleOrDefaultAsync(item => item.Id == deliveryJobId, cancellationToken);
        if (job is null) return Results.NotFound();
        if (job.Status != "AwaitingAssignment" || job.Order.Status != "ReadyForPickup")
            return Results.Conflict(new { message = "Only orders marked ready for courier can be assigned." });

        var courier = await db.CourierProfiles.SingleOrDefaultAsync(profile =>
            profile.UserId == request.CourierUserId && profile.Status == "Active" &&
            profile.IsAvailable, cancellationToken);
        if (courier is null) return Results.Conflict(new { message = "Choose an approved, available courier." });
        if (await db.CourierAssignments.AnyAsync(assignment =>
                assignment.CourierUserId == courier.UserId &&
                (assignment.Status == "Offered" || assignment.Status == "Accepted"), cancellationToken))
            return Results.Conflict(new { message = "This courier already has an active delivery." });

        var now = DateTimeOffset.UtcNow;
        var previousStatus = job.Order.Status;
        job.Status = "Assigned";
        courier.IsAvailable = false;
        job.Assignments.Add(new CourierAssignment
        {
            CourierUserId = courier.UserId,
            AssignedByUserId = admin.Id,
            Status = "Offered",
            AssignedAtUtc = now
        });
        job.Events.Add(new DeliveryEvent
        {
            ActorUserId = admin.Id,
            EventType = "AssignmentOffered",
            OccurredAtUtc = now
        });
        job.Order.Status = "CourierAssigned";
        job.Order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = job.OrderId,
            ActorUserId = admin.Id,
            FromStatus = previousStatus,
            ToStatus = job.Order.Status,
            OccurredAtUtc = now
        });

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Results.Conflict(new { message = "The courier or order was assigned by another dispatcher. Refresh and try again." });
        }

        return Results.Ok(new { message = "Courier assignment offered. The customer can see the delivery code after pickup." });
    }
}
