using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class TripEventController(ITripEventService tripEventService) : FormController
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid tripId)
    {
        var events = await tripEventService.GetEvents(tripId);
        return events == null ? NotFound() : View(events);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid tripId)
    {
        var tripEvent = await tripEventService.GetCreateForm(tripId);
        return tripEvent == null ? NotFound() : View(tripEvent);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TripEventFormModel tripEvent)
    {
        // A new event has no id, whatever the request says.
        tripEvent.Id = Guid.Empty;
        if (!ModelState.IsValid)
        {
            return await Redisplay(tripEvent);
        }

        var result = await tripEventService.AddEvent(tripEvent);
        return FormResult(result, tripEvent, new { tripId = tripEvent.TripId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var tripEvent = await tripEventService.GetEditForm(id);
        return tripEvent == null ? NotFound() : View(tripEvent);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(TripEventFormModel tripEvent)
    {
        if (!ModelState.IsValid)
        {
            return await Redisplay(tripEvent);
        }

        var result = await tripEventService.UpdateEvent(tripEvent);
        return FormResult(result, tripEvent, new { tripId = tripEvent.TripId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, Guid tripId)
    {
        return ButtonResult(await tripEventService.DeleteEvent(id), nameof(Index), route: new { tripId });
    }

    // For a form that did not reach the service, which would otherwise report an unknown id.
    private async Task<IActionResult> Redisplay(TripEventFormModel tripEvent)
    {
        var stored = tripEvent.Id == Guid.Empty
            ? await tripEventService.GetCreateForm(tripEvent.TripId)
            : await tripEventService.GetEditForm(tripEvent.Id);
        if (stored == null)
        {
            return NotFound();
        }

        tripEvent.TripId = stored.TripId;
        return View(tripEvent);
    }
}
