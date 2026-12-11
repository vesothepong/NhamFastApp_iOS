
namespace NhamFast.Api.Models;

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }

    public string PaymentMethod { get; set; } = "CashOnDelivery";

    public string PaymentStatus { get; set; } = "Pending";

    public decimal Amount { get; set; }

    public string CurrencyCode { get; set; } = "USD";

    public DateTimeOffset? PaidAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? CashCollectedByUserId { get; set; }

    public DateTimeOffset? CashCollectedAtUtc { get; set; }

    // Navigation property
    public Order Order { get; set; } = null!;

    public ICollection<PaymentTransaction> Transactions { get; set; }
        = new List<PaymentTransaction>();
}
