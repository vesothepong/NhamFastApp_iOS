namespace NhamFast.Api.Models;

public class DeliveryZoneDistrict
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DeliveryZoneId { get; set; }

    public string City { get; set; } = string.Empty;

    public string District { get; set; } = string.Empty;

    public DeliveryZone DeliveryZone { get; set; } = null!;
}
