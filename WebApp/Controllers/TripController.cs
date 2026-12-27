using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class TripController(ITripService tripService) : FormController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await tripService.GetTrips());
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var trip = await tripService.GetTrip(id);
        return trip == null ? NotFound() : View(trip);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new TripFormModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(TripFormModel trip)
    {
        if (!ModelState.IsValid)
        {
            return View(trip);
        }

        return FormResult(await tripService.AddTrip(trip), trip);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var trip = await tripService.GetTripForm(id);
        return trip == null ? NotFound() : View(trip);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(TripFormModel trip)
    {
        if (!ModelState.IsValid)
        {
            return View(trip);
        }

        return FormResult(await tripService.UpdateTrip(trip), trip);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await tripService.DeleteTrip(id);
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
