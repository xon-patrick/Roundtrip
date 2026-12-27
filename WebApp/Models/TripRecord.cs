namespace WebApp.Models;

public class TripRecord
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Destination { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Currency { get; set; } = null!;
    public int MemberCount { get; set; }
}
