namespace WebApp.Models;

public class SettlementRecord
{
    public Guid Id { get; set; }
    public string FromName { get; set; } = null!;
    public string ToName { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}
