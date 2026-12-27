using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class SettlementService(WebAppDatabaseContext context, IBalanceService balanceService) : ISettlementService
{
    private const string OutdatedDebtError =
        "Datoria s-a schimbat sau a fost deja achitată. Verificați plățile propuse.";

    public async Task<List<SettlementRecord>> GetSettlements(Guid tripId)
    {
        var records = await context.Set<Settlement>()
            .Where(settlement => settlement.TripId == tripId)
            .OrderByDescending(settlement => settlement.CreatedAt)
            .ThenBy(settlement => settlement.Id)
            .Select(settlement => new SettlementRecord
            {
                Id = settlement.Id,
                FromName = settlement.FromUser.FirstName + " " + settlement.FromUser.LastName,
                ToName = settlement.ToUser.FirstName + " " + settlement.ToUser.LastName,
                Amount = settlement.Amount,
                CreatedAt = settlement.CreatedAt
            })
            .ToListAsync();

        // Converted here, because the database cannot do it. The stored value is UTC, but SQLite returns it
        // without a kind, so the kind is set first.
        foreach (var record in records)
        {
            record.CreatedAt = DateTime.SpecifyKind(record.CreatedAt, DateTimeKind.Utc).ToLocalTime();
        }

        return records;
    }

    public async Task<OperationResult> AddSettlement(SettlementAddModel settlement)
    {
        var balances = await balanceService.GetBalances(settlement.TripId);
        if (balances == null)
        {
            return OperationResult.NotFound();
        }

        // Only a payment proposed now is accepted, so a repeated or outdated request changes nothing.
        var proposed = new DebtTransfer(settlement.FromUserId, settlement.ToUserId, settlement.Amount);
        if (!balances.Transfers.Contains(proposed))
        {
            return OperationResult.Fail(OutdatedDebtError);
        }

        context.Add(new Settlement
        {
            TripId = settlement.TripId,
            FromUserId = settlement.FromUserId,
            ToUserId = settlement.ToUserId,
            Amount = settlement.Amount,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteSettlement(Guid id)
    {
        var entry = await context.Set<Settlement>().FirstOrDefaultAsync(settlement => settlement.Id == id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }
}
