using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface IDebtSimplifier
{
    /// <summary>The payments that bring every balance to zero. The balances must sum to zero.</summary>
    IReadOnlyList<DebtTransfer> Simplify(IReadOnlyList<MemberBalance> balances);
}
