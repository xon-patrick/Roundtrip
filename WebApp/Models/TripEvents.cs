namespace WebApp.Models;

public class TripEvents
{
    public Guid TripId { get; set; }
    public string TripName { get; set; } = null!;
    public string Currency { get; set; } = null!;
    public List<TripEventRecord> Events { get; set; } = [];

    /// <summary>Informative only: it never enters the balances.</summary>
    public decimal TotalEstimatedCost { get; set; }
}
