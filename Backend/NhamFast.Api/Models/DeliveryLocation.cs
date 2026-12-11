namespace NhamFast.Api.Models;

// Stores only the latest courier position for an active delivery. The row is
// removed when the delivery becomes terminal, avoiding a permanent route history.
public class DeliveryLocation
{
    public Guid DeliveryJobId { get; set; }

    public Guid CourierUserId { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double? AccuracyMeters { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DeliveryJob DeliveryJob { get; set; } = null!;
}
