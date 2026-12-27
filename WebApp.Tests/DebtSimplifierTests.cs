using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public class DebtSimplifierTests
{
    private readonly DebtSimplifier _simplifier = new();

    [Fact]
    public void Simplify_PaysTheLargestDebtFirst()
    {
        var transfers = _simplifier.Simplify([Balance(1, 50), Balance(2, -20), Balance(3, -30)]);

        Assert.Equal([Transfer(3, 1, 30), Transfer(2, 1, 20)], transfers);
    }

    [Fact]
    public void Simplify_ShortensAChainAndSkipsZeroBalances()
    {
        var transfers = _simplifier.Simplify([Balance(1, -10), Balance(2, 0), Balance(3, 10)]);

        Assert.Equal([Transfer(1, 3, 10)], transfers);
    }

    [Fact]
    public void Simplify_BreaksTiesByUserId()
    {
        var transfers = _simplifier.Simplify([Balance(4, -10), Balance(2, 10), Balance(3, -10), Balance(1, 10)]);

        Assert.Equal([Transfer(3, 1, 10), Transfer(4, 2, 10)], transfers);
    }

    [Fact]
    public void Simplify_OfSettledBalancesIsEmpty()
    {
        Assert.Empty(_simplifier.Simplify([Balance(1, 0), Balance(2, 0.00m)]));
        Assert.Empty(_simplifier.Simplify([]));
    }

    [Fact]
    public void Simplify_RejectsBalancesThatDoNotSumToZero()
    {
        Assert.Throws<ArgumentException>(() => _simplifier.Simplify([Balance(1, 10), Balance(2, -9.99m)]));
    }

    [Fact]
    public void Simplify_SettlesFivePeopleInAtMostFourPayments()
    {
        MemberBalance[] balances =
        [
            Balance(1, 70.01m), Balance(2, 29.99m), Balance(3, -33.34m), Balance(4, -33.33m), Balance(5, -33.33m)
        ];

        var transfers = _simplifier.Simplify(balances);

        Assert.InRange(transfers.Count, 1, 4);
        Assert.All(transfers, transfer => Assert.True(transfer.Amount > 0));
        var left = balances.ToDictionary(balance => balance.UserId, balance => balance.Amount);
        foreach (var transfer in transfers)
        {
            left[transfer.FromUserId] += transfer.Amount;
            left[transfer.ToUserId] -= transfer.Amount;
        }

        Assert.All(left.Values, amount => Assert.Equal(0m, amount));
    }

    private static Guid Id(int number) => new(number, 0, 0, new byte[8]);

    private static MemberBalance Balance(int user, decimal amount) => new(Id(user), $"U{user}", amount);

    private static DebtTransfer Transfer(int from, int to, decimal amount) => new(Id(from), Id(to), amount);
}
