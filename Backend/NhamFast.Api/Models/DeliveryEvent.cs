namespace NhamFast.Api.Models;

public class DeliveryEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DeliveryJobId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DeliveryJob DeliveryJob { get; set; } = null!;
}
