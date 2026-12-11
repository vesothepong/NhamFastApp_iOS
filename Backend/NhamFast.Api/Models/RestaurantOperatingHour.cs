namespace NhamFast.Api.Models;

public class RestaurantOperatingHour
{
    public Guid RestaurantId { get; set; }

    // Sunday = 0 through Saturday = 6, using Phnom Penh local time.
    public short DayOfWeek { get; set; }

    public TimeOnly? OpensAt { get; set; }

    public TimeOnly? ClosesAt { get; set; }

    public bool IsClosed { get; set; }

    public Restaurant Restaurant { get; set; } = null!;
}
