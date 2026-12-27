namespace WebApp.Database.Entities;

public class Expense
{
    public Guid Id { get; set; }
    public Guid TripId { get; set; }
    public Guid PaidByUserId { get; set; }
    public string Description { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public SplitType SplitType { get; set; }
    public Trip Trip { get; set; } = null!;
    public User PaidByUser { get; set; } = null!;
    public ICollection<ExpenseShare> Shares { get; set; } = [];
}
