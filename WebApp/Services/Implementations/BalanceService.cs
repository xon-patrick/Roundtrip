using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class BalanceService(
    WebAppDatabaseContext context,
    ITripMemberService memberService,
    IDebtSimplifier debtSimplifier) : IBalanceService
{
    public async Task<TripBalances?> GetBalances(Guid tripId)
    {
        var trip = await context.Set<Trip>().AsNoTracking().FirstOrDefaultAsync(e => e.Id == tripId);
        if (trip == null)
        {
            return null;
        }

        var members = await memberService.GetMembers(tripId);
        var expenses = await context.Set<Expense>()
            .AsNoTracking()
            .Include(expense => expense.Shares)
            .Where(expense => expense.TripId == tripId)
            .ToListAsync();
        var settlements = await context.Set<Settlement>()
            .AsNoTracking()
            .Where(settlement => settlement.TripId == tripId)
            .ToListAsync();

        // Whoever appears in an expense or a payment is a member, see TripMemberService.RemoveMember.
        var amounts = members.ToDictionary(member => member.Id, _ => 0m);
        foreach (var expense in expenses)
        {
            amounts[expense.PaidByUserId] += expense.Amount;
            foreach (var share in expense.Shares)
            {
                amounts[share.UserId] -= share.Amount;
            }
        }

        foreach (var settlement in settlements)
        {
            amounts[settlement.FromUserId] += settlement.Amount;
            amounts[settlement.ToUserId] -= settlement.Amount;
        }

        var balances = members
            .Select(member => new MemberBalance(member.Id, member.FullName, amounts[member.Id]))
            .ToList();

        return new TripBalances
        {
            TripId = trip.Id,
            TripName = trip.Name,
            Currency = trip.Currency,
            Members = balances,
            Transfers = debtSimplifier.Simplify(balances)
        };
    }
}
