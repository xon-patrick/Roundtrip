using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class BalanceController(IBalanceService balanceService, ISettlementService settlementService) : FormController
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid tripId)
    {
        var balances = await balanceService.GetBalances(tripId);
        return balances == null
            ? NotFound()
            : View(new BalancePage
            {
                Balances = balances,
                Settlements = await settlementService.GetSettlements(tripId)
            });
    }

    [HttpPost]
    public async Task<IActionResult> Add(SettlementAddModel settlement)
    {
        return BackToBalances(await settlementService.AddSettlement(settlement), settlement.TripId);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, Guid tripId)
    {
        return BackToBalances(await settlementService.DeleteSettlement(id), tripId);
    }

    private IActionResult BackToBalances(OperationResult result, Guid tripId) =>
        ButtonResult(result, nameof(Index), route: new { tripId });
}
