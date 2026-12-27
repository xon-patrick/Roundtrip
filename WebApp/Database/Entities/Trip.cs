namespace WebApp.Database.Entities;

public class Trip
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Destination { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Currency { get; set; } = null!;
    public ICollection<TripMember> Members { get; set; } = [];
    public ICollection<Expense> Expenses { get; set; } = [];
    public ICollection<TripEvent> Events { get; set; } = [];
    public ICollection<Settlement> Settlements { get; set; } = [];

    /// <summary>Whether the moment is on a day of the period, at any hour; the first and the last day count.</summary>
    public static bool IsWithinPeriod(DateTime moment, DateOnly startDate, DateOnly endDate)
    {
        var date = DateOnly.FromDateTime(moment);
        return date >= startDate && date <= endDate;
    }
}
