namespace NhamFast.Api.Models;

public class DeliveryZone
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = "Phnom Penh";

    public decimal DeliveryFee { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<DeliveryZoneDistrict> Districts { get; set; }
        = new List<DeliveryZoneDistrict>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
