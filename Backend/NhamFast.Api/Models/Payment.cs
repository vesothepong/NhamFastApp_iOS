
namespace NhamFast.Api.Models;

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }

    public string PaymentMethod { get; set; } = "CashOnDelivery";

    public string PaymentStatus { get; set; } = "Pending";

    public decimal Amount { get; set; }

    public DateTimeOffset? PaidAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation property
    public Order Order { get; set; } = null!;
}
