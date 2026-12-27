using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface IExpenseService
{
    /// <summary>The expenses of the trip, the latest date first.</summary>
    Task<TripExpenses?> GetExpenses(Guid tripId);

    /// <summary>A new expense of the trip: today, split equally between all members.</summary>
    Task<ExpenseFormModel?> GetCreateForm(Guid tripId);

    Task<ExpenseFormModel?> GetEditForm(Guid id);

    /// <summary>
    /// Rebuilds the payers and the participants, one per member of the trip, keeping what was entered.
    /// An existing expense always gets its stored trip.
    /// </summary>
    Task PopulateOptions(ExpenseFormModel form);

    Task<OperationResult> AddExpense(ExpenseFormModel expense);

    /// <summary>The expense stays in its trip: <c>TripId</c> of the form is overwritten with the stored one.</summary>
    Task<OperationResult> UpdateExpense(ExpenseFormModel expense);

    Task<OperationResult> DeleteExpense(Guid id);
}
