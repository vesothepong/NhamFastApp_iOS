namespace NhamFast.Api.Models;

public class CourierAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DeliveryJobId { get; set; }

    public Guid CourierUserId { get; set; }

    public Guid? AssignedByUserId { get; set; }

    public string Status { get; set; } = "Offered";

    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? RespondedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? Notes { get; set; }

    public DeliveryJob DeliveryJob { get; set; } = null!;

    public User Courier { get; set; } = null!;
}
