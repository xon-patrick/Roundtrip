namespace WebApp.Models;

public class TripExpenses
{
    public Guid TripId { get; set; }
    public string TripName { get; set; } = null!;
    public string Currency { get; set; } = null!;
    public List<ExpenseRecord> Expenses { get; set; } = [];
}
