
namespace NhamFast.Api.Models;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid RestaurantId { get; set; }

    public Guid? AddressId { get; set; }

    public Guid? DeliveryZoneId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public decimal Subtotal { get; set; }

    public decimal DeliveryFee { get; set; }

    public decimal TotalAmount { get; set; }

    public string CurrencyCode { get; set; } = "USD";

    public string DeliveryAddressLabel { get; set; } = string.Empty;

    public string DeliveryRecipientName { get; set; } = string.Empty;

    public string DeliveryPhoneNumber { get; set; } = string.Empty;

    public string DeliveryAddressLine { get; set; } = string.Empty;

    public string DeliveryDistrict { get; set; } = string.Empty;

    public string DeliveryCity { get; set; } = string.Empty;

    public double? DeliveryLatitude { get; set; }

    public double? DeliveryLongitude { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;

    public Restaurant Restaurant { get; set; } = null!;

    public Address? Address { get; set; }

    public DeliveryZone? DeliveryZone { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();

    public Payment? Payment { get; set; }

    public DeliveryJob? DeliveryJob { get; set; }

    public ICollection<OrderStatusHistory> StatusHistory { get; set; }
        = new List<OrderStatusHistory>();
}
