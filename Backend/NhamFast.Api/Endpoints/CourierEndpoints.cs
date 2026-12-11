using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NhamFast.Api.Contracts;
using NhamFast.Api.Data;
using NhamFast.Api.Models;
using NhamFast.Api.Services;
using System.Security.Claims;

namespace NhamFast.Api.Endpoints;

public static class CourierEndpoints
{
    public static IEndpointRouteBuilder MapCourierEndpoints(this IEndpointRouteBuilder app)
    {
        var signedIn = app.MapGroup("/api/courier").RequireAuthorization()
            .WithTags("NhamFast courier");
        signedIn.MapPost("/application", Apply).WithName("ApplyForCourierAccess");
        signedIn.MapGet("/profile", GetProfile).WithName("GetCourierProfile");

        var courier = signedIn.MapGroup("")
            .RequireAuthorization(policy => policy.RequireRole(NhamFastRoles.Courier));
        courier.MapPut("/availability", SetAvailability).WithName("SetCourierAvailability");
        courier.MapGet("/assignments", GetAssignments).WithName("GetCourierAssignments");
        courier.MapPost("/assignments/{id:guid}/accept", (Guid id, ClaimsPrincipal principal,
            UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken) =>
            Respond(id, true, principal, users, db, cancellationToken)).WithName("AcceptCourierAssignment");
        courier.MapPost("/assignments/{id:guid}/decline", (Guid id, ClaimsPrincipal principal,
            UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken) =>
            Respond(id, false, principal, users, db, cancellationToken)).WithName("DeclineCourierAssignment");
        courier.MapPost("/assignments/{id:guid}/pickup", PickUp).WithName("PickUpDelivery");
        courier.MapPut("/jobs/{deliveryJobId:guid}/location", UpdateLocation)
            .WithName("UpdateCourierLocation");
        courier.MapPost("/assignments/{id:guid}/complete", CompleteDelivery)
            .WithName("CompleteDelivery");
        return app;
    }

    private static async Task<IResult> Apply(ApplyCourierRequest request,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var vehicle = request.VehicleType?.Trim();
        var plate = request.VehiclePlate?.Trim();
        if (string.IsNullOrWhiteSpace(vehicle) || vehicle.Length > 50)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["vehicleType"] = ["Enter a vehicle type up to 50 characters."]
            });
        if (plate?.Length > 30)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["vehiclePlate"] = ["Use 30 characters or fewer."]
            });
        if (await db.CourierProfiles.AnyAsync(profile => profile.UserId == user.Id,
                cancellationToken))
            return Results.Conflict(new { message = "A courier application already exists for this account." });

        var profile = new CourierProfile
        {
            UserId = user.Id,
            VehicleType = vehicle,
            VehiclePlate = string.IsNullOrWhiteSpace(plate) ? null : plate,
            Status = "PendingApproval",
            IsAvailable = false
        };
        db.CourierProfiles.Add(profile);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created("/api/courier/profile", new CourierApplicationDto(
            profile.Status, profile.VehicleType, profile.VehiclePlate, profile.CreatedAtUtc));
    }

    private static async Task<IResult> GetProfile(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var profile = await db.CourierProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
        return profile is null ? Results.NotFound() : Results.Ok(ToDto(profile));
    }

    private static async Task<IResult> SetAvailability(CourierAvailabilityRequest request,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var profile = await db.CourierProfiles.SingleOrDefaultAsync(item =>
            item.UserId == user.Id && item.Status == "Active", cancellationToken);
        if (profile is null) return Results.Forbid();
        var hasActiveAssignment = await db.CourierAssignments.AnyAsync(assignment =>
            assignment.CourierUserId == user.Id &&
            (assignment.Status == "Offered" || assignment.Status == "Accepted"), cancellationToken);
        if (request.IsAvailable && hasActiveAssignment)
            return Results.Conflict(new { message = "Finish or decline your current delivery before going available." });
        profile.IsAvailable = request.IsAvailable;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToDto(profile));
    }

    private static async Task<IResult> GetAssignments(ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var assignments = await db.CourierAssignments.AsNoTracking()
            .Include(assignment => assignment.DeliveryJob)
                .ThenInclude(job => job.Order).ThenInclude(order => order.Restaurant)
            .Include(assignment => assignment.DeliveryJob)
                .ThenInclude(job => job.Order).ThenInclude(order => order.Payment)
            .Where(assignment => assignment.CourierUserId == user.Id &&
                (assignment.Status == "Offered" || assignment.Status == "Accepted"))
            .OrderBy(assignment => assignment.AssignedAtUtc)
            .ToListAsync(cancellationToken);
        return Results.Ok(assignments.Select(ToAssignmentDto).ToArray());
    }

    private static async Task<IResult> Respond(Guid id, bool accept,
        ClaimsPrincipal principal, UserManager<User> users, NhamFastDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var assignment = await db.CourierAssignments.Include(item => item.DeliveryJob)
            .ThenInclude(job => job.Order)
            .SingleOrDefaultAsync(item => item.Id == id && item.CourierUserId == user.Id,
                cancellationToken);
        if (assignment is null) return Results.NotFound();
        if (assignment.Status != "Offered")
            return Results.Conflict(new { message = "This delivery offer is no longer waiting for a response." });
        var profile = await db.CourierProfiles.SingleAsync(item => item.UserId == user.Id,
            cancellationToken);
        var now = DateTimeOffset.UtcNow;
        assignment.RespondedAtUtc = now;
        if (accept)
        {
            assignment.Status = "Accepted";
            assignment.DeliveryJob.Status = "Accepted";
            assignment.DeliveryJob.Events.Add(new DeliveryEvent
            {
                ActorUserId = user.Id,
                EventType = "AssignmentAccepted",
                OccurredAtUtc = now
            });
        }
        else
        {
            assignment.Status = "Declined";
            assignment.DeliveryJob.Status = "AwaitingAssignment";
            assignment.DeliveryJob.ConfirmationCodeProtected = null;
            assignment.DeliveryJob.ConfirmationCodeExpiresAtUtc = null;
            profile.IsAvailable = true;
            var order = assignment.DeliveryJob.Order;
            var oldStatus = order.Status;
            order.Status = "ReadyForPickup";
            order.StatusHistory.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                ActorUserId = user.Id,
                FromStatus = oldStatus,
                ToStatus = order.Status,
                Reason = "Courier declined assignment",
                OccurredAtUtc = now
            });
            assignment.DeliveryJob.Events.Add(new DeliveryEvent
            {
                ActorUserId = user.Id,
                EventType = "AssignmentDeclined",
                OccurredAtUtc = now
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new
        {
            assignmentStatus = assignment.Status,
            deliveryStatus = assignment.DeliveryJob.Status
        });
    }

    private static async Task<IResult> PickUp(Guid id, ClaimsPrincipal principal,
        UserManager<User> users, NhamFastDbContext db,
        DeliveryConfirmationCodes confirmationCodes, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var assignment = await db.CourierAssignments.Include(item => item.DeliveryJob)
            .ThenInclude(job => job.Order)
            .SingleOrDefaultAsync(item => item.Id == id && item.CourierUserId == user.Id,
                cancellationToken);
        if (assignment is null) return Results.NotFound();
        if (assignment.Status != "Accepted" || assignment.DeliveryJob.Status != "Accepted")
            return Results.Conflict(new { message = "Accept the delivery before marking it picked up." });

        var now = DateTimeOffset.UtcNow;
        var order = assignment.DeliveryJob.Order;
        var oldStatus = order.Status;
        order.Status = "OutForDelivery";
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            ActorUserId = user.Id,
            FromStatus = oldStatus,
            ToStatus = order.Status,
            OccurredAtUtc = now
        });
        assignment.DeliveryJob.Status = "PickedUp";
        assignment.DeliveryJob.ConfirmationCodeProtected = confirmationCodes.Protect(
            confirmationCodes.Generate());
        assignment.DeliveryJob.ConfirmationCodeExpiresAtUtc = now.AddHours(12);
        assignment.DeliveryJob.ConfirmationCodeFailedAttempts = 0;
        assignment.DeliveryJob.Events.Add(new DeliveryEvent
        {
            ActorUserId = user.Id,
            EventType = "PickedUp",
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { order.Id, order.OrderNumber, order.Status });
    }

    private static async Task<IResult> UpdateLocation(Guid deliveryJobId,
        CourierLocationRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, CancellationToken cancellationToken)
    {
        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180 ||
            request.AccuracyMeters is < 0 or > 10_000)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["location"] = ["Enter valid map coordinates and GPS accuracy."]
            });
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var job = await db.DeliveryJobs.Include(item => item.CurrentLocation)
            .SingleOrDefaultAsync(item => item.Id == deliveryJobId, cancellationToken);
        if (job is null) return Results.NotFound();
        var assigned = await db.CourierAssignments.AnyAsync(assignment =>
            assignment.DeliveryJobId == job.Id && assignment.CourierUserId == user.Id &&
            assignment.Status == "Accepted", cancellationToken);
        if (!assigned || job.Status != "PickedUp") return Results.Forbid();

        var now = DateTimeOffset.UtcNow;
        if (job.CurrentLocation is null)
        {
            job.CurrentLocation = new DeliveryLocation
            {
                DeliveryJobId = job.Id,
                CourierUserId = user.Id,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                AccuracyMeters = request.AccuracyMeters,
                UpdatedAtUtc = now
            };
        }
        else
        {
            job.CurrentLocation.CourierUserId = user.Id;
            job.CurrentLocation.Latitude = request.Latitude;
            job.CurrentLocation.Longitude = request.Longitude;
            job.CurrentLocation.AccuracyMeters = request.AccuracyMeters;
            job.CurrentLocation.UpdatedAtUtc = now;
        }
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new CourierLocationDto(request.Latitude, request.Longitude,
            request.AccuracyMeters, now));
    }

    private static async Task<IResult> CompleteDelivery(Guid id,
        DeliveryCodeRequest request, ClaimsPrincipal principal, UserManager<User> users,
        NhamFastDbContext db, DeliveryConfirmationCodes codes,
        CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim();
        if (code is null || code.Length != 4 || code.Any(character => !char.IsAsciiDigit(character)))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["code"] = ["Enter the customer's 4-digit delivery code."]
            });
        var user = await users.GetUserAsync(principal);
        if (user is null || !user.IsActive) return Results.Unauthorized();
        var assignment = await db.CourierAssignments.Include(item => item.DeliveryJob)
            .ThenInclude(job => job.Order).ThenInclude(order => order.Payment)
            .SingleOrDefaultAsync(item => item.Id == id && item.CourierUserId == user.Id,
                cancellationToken);
        if (assignment is null) return Results.NotFound();
        var job = assignment.DeliveryJob;
        if (assignment.Status != "Accepted" || job.Status != "PickedUp")
            return Results.Conflict(new { message = "Only a picked-up delivery can be completed." });
        if (job.ConfirmationCodeFailedAttempts >= 5)
            return Results.Conflict(new { message = "The delivery code is locked. Contact NhamFast operations." });
        if (job.ConfirmationCodeProtected is null || job.ConfirmationCodeExpiresAtUtc <= DateTimeOffset.UtcNow)
            return Results.Conflict(new { message = "The delivery code has expired. Contact NhamFast operations." });
        if (!codes.Matches(job.ConfirmationCodeProtected, code))
        {
            job.ConfirmationCodeFailedAttempts++;
            job.Events.Add(new DeliveryEvent
            {
                ActorUserId = user.Id,
                EventType = "ConfirmationCodeFailed",
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["code"] = [job.ConfirmationCodeFailedAttempts >= 5
                    ? "Too many incorrect codes. Contact NhamFast operations."
                    : "That code does not match. Ask the customer to check their order screen."]
            });
        }

        var now = DateTimeOffset.UtcNow;
        var order = job.Order;
        var oldStatus = order.Status;
        order.Status = "Delivered";
        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            ActorUserId = user.Id,
            FromStatus = oldStatus,
            ToStatus = order.Status,
            OccurredAtUtc = now
        });
        assignment.Status = "Completed";
        assignment.CompletedAtUtc = now;
        job.Status = "Delivered";
        job.DeliveredAtUtc = now;
        job.Events.Add(new DeliveryEvent
        {
            ActorUserId = user.Id,
            EventType = "Delivered",
            OccurredAtUtc = now
        });
        if (job.CurrentLocation is not null) db.DeliveryLocations.Remove(job.CurrentLocation);
        var courier = await db.CourierProfiles.SingleAsync(profile => profile.UserId == user.Id,
            cancellationToken);
        courier.IsAvailable = true;

        var payment = order.Payment;
        if (payment is not null && payment.PaymentMethod == "CashOnDelivery" &&
            payment.PaymentStatus != "Paid")
        {
            payment.PaymentStatus = "Paid";
            payment.PaidAtUtc = now;
            payment.CashCollectedByUserId = user.Id;
            payment.CashCollectedAtUtc = now;
            payment.Transactions.Add(new PaymentTransaction
            {
                TransactionType = "CashCollection",
                Status = "Succeeded",
                Amount = payment.Amount,
                CurrencyCode = payment.CurrencyCode,
                RecordedByUserId = user.Id,
                IdempotencyKey = $"cash-delivery-{job.Id:N}",
                CreatedAtUtc = now,
                CompletedAtUtc = now
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { order.Id, order.OrderNumber, order.Status, paymentStatus = payment?.PaymentStatus });
    }

    private static CourierProfileDto ToDto(CourierProfile profile) =>
        new(profile.UserId, profile.Status, profile.VehicleType, profile.VehiclePlate,
            profile.IsAvailable, profile.CreatedAtUtc);

    private static CourierAssignmentDto ToAssignmentDto(CourierAssignment assignment)
    {
        var order = assignment.DeliveryJob.Order;
        var cashToCollect = order.Payment?.PaymentMethod == "CashOnDelivery" &&
            order.Payment.PaymentStatus != "Paid" ? order.TotalAmount : 0;
        return new CourierAssignmentDto(assignment.Id, assignment.DeliveryJobId,
            order.Id, order.OrderNumber, assignment.Status, assignment.DeliveryJob.Status,
            order.Restaurant.Name,
            order.DeliveryRecipientName, order.DeliveryPhoneNumber,
            order.DeliveryAddressLine, order.DeliveryDistrict, order.DeliveryCity,
            order.DeliveryLatitude, order.DeliveryLongitude, cashToCollect,
            assignment.AssignedAtUtc);
    }
}
