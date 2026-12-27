namespace WebApp.Models;

public class TripEventRecord
{
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public string Location { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public decimal? EstimatedCost { get; set; }
}
