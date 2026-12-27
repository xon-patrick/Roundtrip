using WebApp.Database.Entities;

namespace WebApp.Models;

public class ExpenseRecord
{
    public Guid Id { get; set; }
    public string Description { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string PaidBy { get; set; } = null!;
    public SplitType SplitType { get; set; }
    public List<string> Participants { get; set; } = [];
}
