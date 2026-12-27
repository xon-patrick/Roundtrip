namespace WebApp.Models;

/// <summary>What the balances page shows: where the trip stands and the payments already made.</summary>
public class BalancePage
{
    public TripBalances Balances { get; set; } = null!;
    public List<SettlementRecord> Settlements { get; set; } = [];
}
