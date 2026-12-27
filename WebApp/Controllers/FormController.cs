using Microsoft.AspNetCore.Mvc;
using WebApp.Models;

namespace WebApp.Controllers;

/// <summary>Turns the outcome of a service operation into a response, for forms and for buttons.</summary>
public abstract class FormController : Controller
{
    /// <summary>For create and edit forms, which return to their Index page.</summary>
    protected IActionResult FormResult(OperationResult result, object model, object? indexRoute = null)
    {
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        return RedirectToAction("Index", indexRoute);
    }

    /// <summary>For buttons without a form page: the message of a refusal is shown on the page redirected to.</summary>
    protected IActionResult ButtonResult(
        OperationResult result, string action, string? controller = null, object? route = null)
    {
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(action, controller, route);
    }
}
