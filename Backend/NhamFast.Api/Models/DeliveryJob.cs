namespace NhamFast.Api.Models;

public class DeliveryJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }

    public string Status { get; set; } = "AwaitingAssignment";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? DeliveredAtUtc { get; set; }

    public string? FailureReason { get; set; }

    // Protected with ASP.NET Core Data Protection; only the order owner may read it.
    public string? ConfirmationCodeProtected { get; set; }

    public DateTimeOffset? ConfirmationCodeExpiresAtUtc { get; set; }

    public int ConfirmationCodeFailedAttempts { get; set; }

    public Order Order { get; set; } = null!;

    public ICollection<CourierAssignment> Assignments { get; set; }
        = new List<CourierAssignment>();

    public ICollection<DeliveryEvent> Events { get; set; }
        = new List<DeliveryEvent>();

    public DeliveryLocation? CurrentLocation { get; set; }
}
