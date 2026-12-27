namespace WebApp.Models;

public class TripBalances
{
    public Guid TripId { get; set; }
    public string TripName { get; set; } = null!;
    public string Currency { get; set; } = null!;
    public IReadOnlyList<MemberBalance> Members { get; set; } = [];
    public IReadOnlyList<DebtTransfer> Transfers { get; set; } = [];
}
