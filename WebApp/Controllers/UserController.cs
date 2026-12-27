using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class UserController(IUserService userService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await userService.GetUsers());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserFormModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(UserFormModel user)
    {
        if (!ModelState.IsValid)
        {
            return View(user);
        }

        return FormResult(await userService.AddUser(user), user);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var user = await userService.GetUserForm(id);
        return user == null ? NotFound() : View(user);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(UserFormModel user)
    {
        if (!ModelState.IsValid)
        {
            return View(user);
        }

        return FormResult(await userService.UpdateUser(user), user);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await userService.DeleteUser(id);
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

    private IActionResult FormResult(OperationResult result, UserFormModel user)
    {
        if (result.IsNotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(user);
        }

        return RedirectToAction(nameof(Index));
    }
}
