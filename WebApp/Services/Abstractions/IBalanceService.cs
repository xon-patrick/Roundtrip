using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface IBalanceService
{
    Task<TripBalances?> GetBalances(Guid tripId);
}
