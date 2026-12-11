namespace NhamFast.Api.Models;

public class RestaurantStaffMember
{
    public Guid RestaurantId { get; set; }

    public Guid UserId { get; set; }

    public string Role { get; set; } = "Staff";

    public bool IsActive { get; set; } = true;

    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? AssignedByUserId { get; set; }

    public DateTimeOffset? DeactivatedAtUtc { get; set; }

    public Restaurant Restaurant { get; set; } = null!;

    public User User { get; set; } = null!;
}
