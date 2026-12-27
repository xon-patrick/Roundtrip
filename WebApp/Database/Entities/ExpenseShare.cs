namespace WebApp.Database.Entities;

public class ExpenseShare
{
    public Guid ExpenseId { get; set; }
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public decimal? Percentage { get; set; }
    public Expense Expense { get; set; } = null!;
    public User User { get; set; } = null!;
}
