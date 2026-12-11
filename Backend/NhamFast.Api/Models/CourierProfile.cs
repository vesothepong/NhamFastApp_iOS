namespace NhamFast.Api.Models;

public class CourierProfile
{
    public Guid UserId { get; set; }

    public string VehicleType { get; set; } = string.Empty;

    public string? VehiclePlate { get; set; }

    public string Status { get; set; } = "PendingApproval";

    public bool IsAvailable { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ApprovedAtUtc { get; set; }

    public User User { get; set; } = null!;
}
