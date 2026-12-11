namespace NhamFast.Api.Models;

public class PaymentTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PaymentId { get; set; }

    // Charge, CashCollection, or Refund.
    public string TransactionType { get; set; } = string.Empty;

    // Pending, Succeeded, or Failed.
    public string Status { get; set; } = "Pending";

    public decimal Amount { get; set; }

    public string CurrencyCode { get; set; } = "USD";

    public string? ProviderCode { get; set; }

    public string? ProviderReference { get; set; }

    public string? ProviderEventId { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? RecordedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? FailureCode { get; set; }

    public Payment Payment { get; set; } = null!;
}
