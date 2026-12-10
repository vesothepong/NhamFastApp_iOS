using Microsoft.AspNetCore.Identity;

namespace NhamFast.Api.Models;

public class User : IdentityUser<Guid>
{
    public User() => Id = Guid.NewGuid();

    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Address> Addresses { get; set; } = new List<Address>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<RestaurantStaffMember> RestaurantMemberships { get; set; }
        = new List<RestaurantStaffMember>();
}
