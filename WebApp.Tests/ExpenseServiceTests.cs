using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;
using WebApp.Services.Splitting;

namespace WebApp.Tests;

public sealed class ExpenseServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddExpense_StoresSharesMatchingTotal()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob", "Cora");

        var result = await RunAsync(service => service.AddExpense(NewForm(trip, members)));

        Assert.True(result.Succeeded);
        var expense = await SingleExpenseAsync();
        Assert.Equal((trip.Id, members[0].Id, "Cina", 100m, SplitType.Equal),
            (expense.TripId, expense.PaidByUserId, expense.Description, expense.Amount, expense.SplitType));
        Assert.Equal(trip.StartDate, expense.Date);
        Assert.Equal(3, expense.Shares.Count);
        Assert.Equal(100m, expense.Shares.Sum(share => share.Amount));
    }

    [Fact]
    public async Task AddExpense_GivesTheLeftoverInMemberOrder()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob", "Cora");
        var form = NewForm(trip, members);
        form.Participants.Reverse();

        await RunAsync(service => service.AddExpense(form));

        var shares = (await SingleExpenseAsync()).Shares;
        Assert.Equal(33.34m, shares.Single(share => share.UserId == members[0].Id).Amount);
    }

    [Fact]
    public async Task AddExpense_IgnoresUnselectedParticipants()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        var form = NewForm(trip, members);
        form.Participants[1].Selected = false;

        await RunAsync(service => service.AddExpense(form));

        Assert.Equal([members[0].Id], (await SingleExpenseAsync()).Shares.Select(share => share.UserId));
    }

    [Fact]
    public async Task AddExpense_RejectsPayerOutsideTrip()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var outsider = await _database.AddUserAsync("Dan");
        var form = NewForm(trip, members);
        form.PaidByUserId = outsider.Id;

        await AssertRefusedAsync(form);
    }

    [Fact]
    public async Task AddExpense_RejectsParticipantOutsideTrip()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var outsider = await _database.AddUserAsync("Dan");

        await AssertRefusedAsync(NewForm(trip, [members[0], outsider]));
    }

    [Fact]
    public async Task AddExpense_RejectsMoreThanTwoDecimals()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var form = NewForm(trip, members);
        form.Amount = 10.001m;

        await AssertRefusedAsync(form);
    }

    [Fact]
    public async Task AddExpense_RejectsMissingOrInvalidFields()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        Action<ExpenseFormModel>[] breakers =
        [
            form => form.Description = "  ",
            form => form.Description = new string('a', 256),
            form => form.Amount = null,
            form => form.Amount = 0m,
            form => form.Date = null,
            form => form.PaidByUserId = null,
            form => form.SplitType = (SplitType)99,
            form => form.Participants.Clear()
        ];

        foreach (var breakForm in breakers)
        {
            var form = NewForm(trip, members);
            breakForm(form);
            await AssertRefusedAsync(form);
        }
    }

    [Fact]
    public async Task UpdateExpense_ReplacesShares()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob", "Cora");
        var form = await AddAsync(NewForm(trip, members));
        form.Participants[0].Selected = false;
        form.Amount = 50m;

        var result = await RunAsync(service => service.UpdateExpense(form));

        Assert.True(result.Succeeded);
        var expense = await SingleExpenseAsync();
        Assert.Equal(50m, expense.Amount);
        Assert.Equal(2, expense.Shares.Count);
        Assert.Equal([25m, 25m], expense.Shares.Select(share => share.Amount));
        Assert.DoesNotContain(expense.Shares, share => share.UserId == members[0].Id);
    }

    [Fact]
    public async Task UpdateExpense_CanAddARemovedParticipantAgain()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        var form = await AddAsync(NewForm(trip, members));
        form.Participants[1].Selected = false;
        await RunAsync(service => service.UpdateExpense(form));
        form.Participants[1].Selected = true;

        var result = await RunAsync(service => service.UpdateExpense(form));

        Assert.True(result.Succeeded);
        Assert.Equal([50m, 50m], (await SingleExpenseAsync()).Shares.Select(share => share.Amount));
    }

    [Fact]
    public async Task UpdateExpense_KeepsOldSharesWhenRefused()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        var form = await AddAsync(NewForm(trip, members));
        form.SplitType = SplitType.Exact;
        form.Participants.ForEach(participant => participant.Value = 1m);

        var result = await RunAsync(service => service.UpdateExpense(form));

        Assert.False(result.Succeeded);
        var expense = await SingleExpenseAsync();
        Assert.Equal(SplitType.Equal, expense.SplitType);
        Assert.Equal([50m, 50m], expense.Shares.Select(share => share.Amount));
    }

    [Fact]
    public async Task UpdateExpense_CannotMoveToAnotherTrip()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var other = await _database.AddTripAsync(await _database.AddUserAsync("Dan"));
        var form = await AddAsync(NewForm(trip, members));
        form.TripId = other.Id;

        var result = await RunAsync(service => service.UpdateExpense(form));

        Assert.True(result.Succeeded);
        Assert.Equal(trip.Id, (await SingleExpenseAsync()).TripId);
        Assert.Equal(trip.Id, form.TripId);
    }

    [Fact]
    public async Task PopulateOptions_UsesTheStoredTripOfAnExistingExpense()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var other = await _database.AddTripAsync(await _database.AddUserAsync("Dan"));
        var form = await AddAsync(NewForm(trip, members));
        form.TripId = other.Id;
        form.Participants.Clear();

        await RunAsync(async service =>
        {
            await service.PopulateOptions(form);
            return true;
        });

        Assert.Equal(trip.Id, form.TripId);
        Assert.Equal([members[0].Id], form.Payers.Select(payer => payer.Id));
        Assert.Equal([("Ana Test", false)], form.Participants.Select(p => (p.Name, p.Selected)));
    }

    [Fact]
    public async Task GetCreateForm_PreselectsAllMembersForToday()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");

        var form = await RunAsync(service => service.GetCreateForm(trip.Id));

        Assert.NotNull(form);
        Assert.Equal((trip.Id, SplitType.Equal, (DateOnly?)DateOnly.FromDateTime(DateTime.Today)),
            (form.TripId, form.SplitType, form.Date));
        Assert.Equal(members.Select(member => member.Id), form.Payers.Select(payer => payer.Id));
        Assert.Equal(members.Select(member => (member.Id, true)),
            form.Participants.Select(p => (p.UserId, p.Selected)));
    }

    [Fact]
    public async Task GetEditForm_RestoresPercentages()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob", "Cora");
        var form = NewForm(trip, members);
        form.SplitType = SplitType.Percentage;
        form.Participants[0].Value = 60m;
        form.Participants[1].Value = 40m;
        form.Participants[2].Selected = false;

        var stored = await AddAsync(form);

        Assert.Equal([60m, 40m, null], stored.Participants.Select(p => p.Value));
        Assert.Equal([true, true, false], stored.Participants.Select(p => p.Selected));
        Assert.Equal((members[0].Id, "Cina", 100m, SplitType.Percentage),
            (stored.PaidByUserId, stored.Description, stored.Amount, stored.SplitType));
    }

    [Fact]
    public async Task GetEditForm_RestoresExactAmountsAndLeavesEqualValuesEmpty()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        var form = NewForm(trip, members);
        form.SplitType = SplitType.Exact;
        form.Participants[0].Value = 70m;
        form.Participants[1].Value = 30m;
        var stored = await AddAsync(form);

        Assert.Equal([70m, 30m], stored.Participants.Select(p => p.Value));

        stored.SplitType = SplitType.Equal;
        await RunAsync(service => service.UpdateExpense(stored));
        var equal = await RunAsync(service => service.GetEditForm(stored.Id));

        Assert.Equal([null, null], equal!.Participants.Select(p => p.Value));
    }

    [Fact]
    public async Task GetExpenses_ReturnsLatestFirstWithNames()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        await AddAsync(NewForm(trip, members));
        var later = NewForm(trip, members);
        later.Description = "Taxi";
        later.Date = trip.StartDate.AddDays(1);
        later.PaidByUserId = members[1].Id;
        await RunAsync(service => service.AddExpense(later));

        var expenses = await RunAsync(service => service.GetExpenses(trip.Id));

        Assert.NotNull(expenses);
        Assert.Equal((trip.Id, trip.Name, "EUR"), (expenses.TripId, expenses.TripName, expenses.Currency));
        Assert.Equal(["Taxi", "Cina"], expenses.Expenses.Select(e => e.Description));
        Assert.Equal("Bob Test", expenses.Expenses[0].PaidBy);
        Assert.Equal(["Ana Test", "Bob Test"], expenses.Expenses[0].Participants);
    }

    [Fact]
    public async Task DeleteExpense_RemovesShares()
    {
        var (trip, members) = await SeedTripAsync("Ana", "Bob");
        var form = await AddAsync(NewForm(trip, members));

        var result = await RunAsync(service => service.DeleteExpense(form.Id));

        Assert.True(result.Succeeded);
        await using var check = _database.CreateContext();
        Assert.False(await check.Set<Expense>().AnyAsync());
        Assert.False(await check.Set<ExpenseShare>().AnyAsync());
    }

    [Fact]
    public async Task UnknownTripOrExpense_IsReportedAsNotFound()
    {
        var (trip, members) = await SeedTripAsync("Ana");
        var unknownTrip = NewForm(trip, members);
        unknownTrip.TripId = Guid.NewGuid();
        var unknownExpense = NewForm(trip, members);
        unknownExpense.Id = Guid.NewGuid();

        Assert.Null(await RunAsync(service => service.GetExpenses(Guid.NewGuid())));
        Assert.Null(await RunAsync(service => service.GetCreateForm(Guid.NewGuid())));
        Assert.Null(await RunAsync(service => service.GetEditForm(Guid.NewGuid())));
        Assert.True((await RunAsync(service => service.AddExpense(unknownTrip))).IsNotFound);
        Assert.True((await RunAsync(service => service.UpdateExpense(unknownExpense))).IsNotFound);
        Assert.True((await RunAsync(service => service.DeleteExpense(Guid.NewGuid()))).IsNotFound);
    }

    public void Dispose() => _database.Dispose();

    // Every call gets its own context, as every request does in the application.
    private async Task<T> RunAsync<T>(Func<ExpenseService, Task<T>> action)
    {
        await using var context = _database.CreateContext();
        return await action(NewService(context));
    }

    private static ExpenseService NewService(WebAppDatabaseContext context) =>
        new(context,
            new TripMemberService(context, new UserService(context)),
            new SplitStrategyResolver(
                [new EqualSplitStrategy(), new ExactSplitStrategy(), new PercentageSplitStrategy()]));

    private async Task<(Trip Trip, User[] Members)> SeedTripAsync(params string[] names)
    {
        var members = new List<User>();
        foreach (var name in names)
        {
            members.Add(await _database.AddUserAsync(name));
        }

        return (await _database.AddTripAsync([.. members]), [.. members]);
    }

    private static ExpenseFormModel NewForm(Trip trip, User[] participants) => new()
    {
        TripId = trip.Id,
        PaidByUserId = participants[0].Id,
        Description = "Cina",
        Amount = 100m,
        Date = trip.StartDate,
        SplitType = SplitType.Equal,
        Participants = participants
            .Select(user => new ExpenseParticipantInput { UserId = user.Id, Selected = true })
            .ToList()
    };

    /// <summary>Adds the expense and returns it as the edit page would load it.</summary>
    private async Task<ExpenseFormModel> AddAsync(ExpenseFormModel form)
    {
        var result = await RunAsync(service => service.AddExpense(form));
        Assert.True(result.Succeeded, result.Error);
        var id = (await SingleExpenseAsync()).Id;
        return (await RunAsync(service => service.GetEditForm(id)))!;
    }

    private async Task AssertRefusedAsync(ExpenseFormModel form)
    {
        var result = await RunAsync(service => service.AddExpense(form));

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        await using var check = _database.CreateContext();
        Assert.False(await check.Set<Expense>().AnyAsync());
    }

    private async Task<Expense> SingleExpenseAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Set<Expense>().Include(expense => expense.Shares).SingleAsync();
    }
}
