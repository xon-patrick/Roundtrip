using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class TripMemberController(ITripMemberService memberService) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Add(Guid tripId, Guid userId)
    {
        return BackToTrip(await memberService.AddMember(tripId, userId), tripId);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(Guid tripId, Guid userId)
    {
        return BackToTrip(await memberService.RemoveMember(tripId, userId), tripId);
    }

    private IActionResult BackToTrip(OperationResult result, Guid tripId)
    {
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction("Details", "Trip", new { id = tripId });
    }
}
