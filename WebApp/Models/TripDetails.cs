namespace WebApp.Models;

public class TripDetails
{
    public TripRecord Trip { get; set; } = null!;
    public List<UserRecord> Members { get; set; } = [];
    public List<UserRecord> AvailableUsers { get; set; } = [];
}
