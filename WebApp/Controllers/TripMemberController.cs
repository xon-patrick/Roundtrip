using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class TripMemberController(ITripMemberService memberService) : FormController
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

    private IActionResult BackToTrip(OperationResult result, Guid tripId) =>
        ButtonResult(result, "Details", "Trip", new { id = tripId });
}
