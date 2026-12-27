using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class DebtSimplifier : IDebtSimplifier
{
    public IReadOnlyList<DebtTransfer> Simplify(IReadOnlyList<MemberBalance> balances)
    {
        if (balances.Sum(balance => balance.Amount) != 0)
        {
            throw new ArgumentException("The balances must sum to zero.", nameof(balances));
        }

        var remaining = balances.ToDictionary(balance => balance.UserId, balance => balance.Amount);
        var transfers = new List<DebtTransfer>();
        // Every payment brings at least one balance to zero, so there are fewer payments than people.
        while (remaining.Values.Any(amount => amount != 0))
        {
            var debtor = remaining.OrderBy(entry => entry.Value).ThenBy(entry => entry.Key).First();
            var creditor = remaining.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key).First();
            var amount = Math.Min(-debtor.Value, creditor.Value);

            transfers.Add(new DebtTransfer(debtor.Key, creditor.Key, amount));
            remaining[debtor.Key] += amount;
            remaining[creditor.Key] -= amount;
        }

        return transfers;
    }
}
