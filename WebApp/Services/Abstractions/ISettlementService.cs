using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface ISettlementService
{
    Task<List<SettlementRecord>> GetSettlements(Guid tripId);
    Task<OperationResult> AddSettlement(SettlementAddModel settlement);
    Task<OperationResult> DeleteSettlement(Guid id);
}
