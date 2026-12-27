using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class ExpenseService(
    WebAppDatabaseContext context,
    ITripMemberService memberService,
    ISplitStrategyResolver strategyResolver) : IExpenseService
{
    private const int MaxDescriptionLength = 255;

    private const string MissingDescriptionError = "Descrierea este obligatorie.";
    private const string DescriptionTooLongError = "Descrierea poate avea cel mult 255 de caractere.";
    private const string MissingDateError = "Data este obligatorie.";
    private const string UnknownSplitTypeError = "Modul de împărțire ales nu este acceptat.";
    private const string PayerNotMemberError = "Cel care a plătit trebuie să participe la excursie.";
    private const string ParticipantNotMemberError = "Toți participanții trebuie să facă parte din excursie.";

    public async Task<TripExpenses?> GetExpenses(Guid tripId)
    {
        var trip = await context.Set<Trip>().FirstOrDefaultAsync(e => e.Id == tripId);
        if (trip == null)
        {
            return null;
        }

        var expenses = await context.Set<Expense>()
            .AsNoTracking()
            .Include(expense => expense.PaidByUser)
            .Include(expense => expense.Shares)
            .ThenInclude(share => share.User)
            .Where(expense => expense.TripId == tripId)
            .OrderByDescending(expense => expense.Date)
            .ThenBy(expense => expense.Description)
            .ThenBy(expense => expense.Id)
            .ToListAsync();

        return new TripExpenses
        {
            TripId = trip.Id,
            TripName = trip.Name,
            Currency = trip.Currency,
            Expenses = expenses.Select(ToRecord).ToList()
        };
    }

    public async Task<ExpenseFormModel?> GetCreateForm(Guid tripId)
    {
        if (!await TripExists(tripId))
        {
            return null;
        }

        var form = new ExpenseFormModel
        {
            TripId = tripId,
            Date = DateOnly.FromDateTime(DateTime.Today),
            SplitType = SplitType.Equal
        };
        await PopulateOptions(form);
        form.Participants.ForEach(participant => participant.Selected = true);
        return form;
    }

    public async Task<ExpenseFormModel?> GetEditForm(Guid id)
    {
        var entry = await context.Set<Expense>()
            .AsNoTracking()
            .Include(expense => expense.Shares)
            .FirstOrDefaultAsync(expense => expense.Id == id);
        if (entry == null)
        {
            return null;
        }

        var form = new ExpenseFormModel
        {
            Id = entry.Id,
            TripId = entry.TripId,
            PaidByUserId = entry.PaidByUserId,
            Description = entry.Description,
            Amount = entry.Amount,
            Date = entry.Date,
            SplitType = entry.SplitType,
            Participants = entry.Shares
                .Select(share => new ExpenseParticipantInput
                {
                    UserId = share.UserId,
                    Selected = true,
                    Value = entry.SplitType switch
                    {
                        SplitType.Exact => share.Amount,
                        SplitType.Percentage => share.Percentage,
                        _ => null
                    }
                })
                .ToList()
        };
        await PopulateOptions(form);
        return form;
    }

    public async Task PopulateOptions(ExpenseFormModel form)
    {
        if (form.Id != Guid.Empty)
        {
            // An unknown expense leaves the trip empty, so the members of a trip named by the request are not shown.
            form.TripId = await context.Set<Expense>()
                .Where(expense => expense.Id == form.Id)
                .Select(expense => expense.TripId)
                .FirstOrDefaultAsync();
        }

        var members = await memberService.GetMembers(form.TripId);
        form.Payers = members;
        form.Participants = members
            .Select(member =>
            {
                var entered = form.Participants.FirstOrDefault(participant => participant.UserId == member.Id);
                return new ExpenseParticipantInput
                {
                    UserId = member.Id,
                    Name = member.FullName,
                    Selected = entered?.Selected ?? false,
                    Value = entered?.Value
                };
            })
            .ToList();
    }

    public async Task<OperationResult> AddExpense(ExpenseFormModel expense)
    {
        if (!await TripExists(expense.TripId))
        {
            return OperationResult.NotFound();
        }

        var split = await ValidateAndSplit(expense);
        if (!split.Succeeded)
        {
            return OperationResult.Fail(split.Error!);
        }

        var entry = new Expense { TripId = expense.TripId };
        Apply(expense, entry);
        foreach (var allocation in split.Value!)
        {
            entry.Shares.Add(ToShare(allocation));
        }

        context.Add(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> UpdateExpense(ExpenseFormModel expense)
    {
        var entry = await context.Set<Expense>()
            .Include(e => e.Shares)
            .FirstOrDefaultAsync(e => e.Id == expense.Id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        expense.TripId = entry.TripId;
        var split = await ValidateAndSplit(expense);
        if (!split.Succeeded)
        {
            return OperationResult.Fail(split.Error!);
        }

        Apply(expense, entry);
        ReplaceShares(entry, split.Value!);
        // One save, so a failure leaves the expense and its old shares as they were.
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteExpense(Guid id)
    {
        var entry = await context.Set<Expense>().FirstOrDefaultAsync(expense => expense.Id == id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        // The database cascades the deletion to the shares.
        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    /// <summary>The shares of the expense, or the first rule it breaks. The amount rules are the strategy's.</summary>
    private async Task<OperationResult<IReadOnlyList<ShareAllocation>>> ValidateAndSplit(ExpenseFormModel form)
    {
        static OperationResult<IReadOnlyList<ShareAllocation>> Fail(string error) =>
            OperationResult<IReadOnlyList<ShareAllocation>>.Fail(error);

        if (string.IsNullOrWhiteSpace(form.Description))
        {
            return Fail(MissingDescriptionError);
        }

        if (form.Description.Trim().Length > MaxDescriptionLength)
        {
            return Fail(DescriptionTooLongError);
        }

        if (form.Date == null)
        {
            return Fail(MissingDateError);
        }

        if (!Enum.IsDefined(form.SplitType))
        {
            return Fail(UnknownSplitTypeError);
        }

        var members = await memberService.GetMembers(form.TripId);
        if (members.All(member => member.Id != form.PaidByUserId))
        {
            return Fail(PayerNotMemberError);
        }

        var selected = form.Participants.Where(participant => participant.Selected).ToList();
        if (selected.Any(participant => members.All(member => member.Id != participant.UserId)))
        {
            return Fail(ParticipantNotMemberError);
        }

        // In member order, so the leftover cents do not depend on the order of the request.
        var participants = members
            .SelectMany(member => selected.Where(participant => participant.UserId == member.Id))
            .Select(participant => new SplitParticipant(participant.UserId, participant.Value))
            .ToList();

        return strategyResolver.Resolve(form.SplitType).Split(form.Amount ?? 0, participants);
    }

    private Task<bool> TripExists(Guid tripId) => context.Set<Trip>().AnyAsync(trip => trip.Id == tripId);

    private static void Apply(ExpenseFormModel form, Expense entry)
    {
        entry.PaidByUserId = form.PaidByUserId!.Value;
        entry.Description = form.Description.Trim();
        entry.Amount = form.Amount!.Value;
        entry.Date = form.Date!.Value;
        entry.SplitType = form.SplitType;
    }

    // Shares are identified by expense and user, so a participant who stays keeps the same row.
    private void ReplaceShares(Expense entry, IReadOnlyList<ShareAllocation> allocations)
    {
        var stored = entry.Shares.ToDictionary(share => share.UserId);
        foreach (var allocation in allocations)
        {
            if (stored.Remove(allocation.UserId, out var share))
            {
                share.Amount = allocation.Amount;
                share.Percentage = allocation.Percentage;
            }
            else
            {
                entry.Shares.Add(ToShare(allocation));
            }
        }

        context.RemoveRange(stored.Values);
    }

    private static ExpenseShare ToShare(ShareAllocation allocation) => new()
    {
        UserId = allocation.UserId,
        Amount = allocation.Amount,
        Percentage = allocation.Percentage
    };

    private static ExpenseRecord ToRecord(Expense expense) => new()
    {
        Id = expense.Id,
        Description = expense.Description,
        Amount = expense.Amount,
        Date = expense.Date,
        PaidBy = FullName(expense.PaidByUser),
        SplitType = expense.SplitType,
        Participants = expense.Shares
            .Select(share => share.User)
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ThenBy(user => user.Id)
            .Select(FullName)
            .ToList()
    };

    private static string FullName(User user) => $"{user.FirstName} {user.LastName}";
}
