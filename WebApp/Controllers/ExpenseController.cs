using Microsoft.AspNetCore.Mvc;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Controllers;

public class ExpenseController(IExpenseService expenseService) : FormController
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid tripId)
    {
        var expenses = await expenseService.GetExpenses(tripId);
        return expenses == null ? NotFound() : View(expenses);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid tripId)
    {
        var expense = await expenseService.GetCreateForm(tripId);
        return expense == null ? NotFound() : View(expense);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ExpenseFormModel expense)
    {
        // A new expense has no id, whatever the request says.
        expense.Id = Guid.Empty;
        if (!ModelState.IsValid)
        {
            return await Redisplay(expense);
        }

        var result = await expenseService.AddExpense(expense);
        return await Finish(result, expense);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var expense = await expenseService.GetEditForm(id);
        return expense == null ? NotFound() : View(expense);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ExpenseFormModel expense)
    {
        if (!ModelState.IsValid)
        {
            return await Redisplay(expense);
        }

        var result = await expenseService.UpdateExpense(expense);
        return await Finish(result, expense);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, Guid tripId)
    {
        return ButtonResult(await expenseService.DeleteExpense(id), nameof(Index), route: new { tripId });
    }

    private async Task<IActionResult> Finish(OperationResult result, ExpenseFormModel expense)
    {
        if (!result.Succeeded && !result.IsNotFound)
        {
            await PopulateOptions(expense);
        }

        return FormResult(result, expense, new { tripId = expense.TripId });
    }

    // For a form that did not reach the service, which would otherwise report an unknown id.
    private async Task<IActionResult> Redisplay(ExpenseFormModel expense)
    {
        var stored = expense.Id == Guid.Empty
            ? await expenseService.GetCreateForm(expense.TripId)
            : await expenseService.GetEditForm(expense.Id);
        if (stored == null)
        {
            return NotFound();
        }

        await PopulateOptions(expense);
        return View(expense);
    }

    private async Task PopulateOptions(ExpenseFormModel expense)
    {
        var entered = expense.Participants.Select(participant => participant.UserId).ToList();
        await expenseService.PopulateOptions(expense);

        // The entered values are kept by position, so after a change of members they would sit next to other names.
        if (!entered.SequenceEqual(expense.Participants.Select(participant => participant.UserId)))
        {
            foreach (var key in ModelState.Keys.Where(key => key.StartsWith(nameof(expense.Participants))).ToList())
            {
                ModelState.Remove(key);
            }
        }
    }
}
