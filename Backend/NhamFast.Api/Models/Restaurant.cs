
namespace NhamFast.Api.Models;

public class Restaurant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string District { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? LogoUrl { get; set; }

    public string? CoverImageUrl { get; set; }

    public bool IsOpen { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public string ApprovalStatus { get; set; } = "Active";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public ICollection<MenuCategory> MenuCategories { get; set; }
        = new List<MenuCategory>();

    public ICollection<MenuItem> MenuItems { get; set; }
        = new List<MenuItem>();

    public ICollection<Order> Orders { get; set; }
        = new List<Order>();

    public ICollection<RestaurantStaffMember> StaffMembers { get; set; }
        = new List<RestaurantStaffMember>();

    public ICollection<RestaurantOperatingHour> OperatingHours { get; set; }
        = new List<RestaurantOperatingHour>();
}
