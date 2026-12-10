namespace NhamFast.Api.Models;

public class RestaurantStaffMember
{
    public Guid RestaurantId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;

    public User User { get; set; } = null!;
}
