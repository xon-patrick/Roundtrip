namespace WebApp.Database.Entities;

public class TripMember
{
    public Guid TripId { get; set; }
    public Guid UserId { get; set; }
    public Trip Trip { get; set; } = null!;
    public User User { get; set; } = null!;
}
