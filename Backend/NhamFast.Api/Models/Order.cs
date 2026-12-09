
namespace NhamFast.Api.Models;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid RestaurantId { get; set; }

    public Guid AddressId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public decimal Subtotal { get; set; }

    public decimal DeliveryFee { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;

    public Restaurant Restaurant { get; set; } = null!;

    public Address Address { get; set; } = null!;

    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();

    public Payment? Payment { get; set; }
}
