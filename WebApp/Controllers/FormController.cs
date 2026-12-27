using Microsoft.AspNetCore.Mvc;
using WebApp.Models;

namespace WebApp.Controllers;

/// <summary>Base for the controllers whose create and edit forms return to their Index page.</summary>
public abstract class FormController : Controller
{
    protected IActionResult FormResult(OperationResult result, object model)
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

        return RedirectToAction("Index");
    }
}
