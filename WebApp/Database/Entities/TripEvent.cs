namespace WebApp.Database.Entities;

public class TripEvent
{
    public Guid Id { get; set; }
    public Guid TripId { get; set; }
    public string Title { get; set; } = null!;
    public string Location { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public decimal? EstimatedCost { get; set; }
    public Trip Trip { get; set; } = null!;
}
