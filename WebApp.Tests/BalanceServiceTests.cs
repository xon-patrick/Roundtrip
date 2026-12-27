using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public sealed class BalanceServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task GetBalances_CombinesExpensesAndSettlements()
    {
        var (trip, a, b, c) = await SeedAsync();
        await AddExpenseAsync(trip, a, (a, 30m), (b, 30m), (c, 30m));

        var before = await GetBalancesAsync(trip.Id);
        await AddAsync(new Settlement
        {
            TripId = trip.Id, FromUserId = b.Id, ToUserId = a.Id, Amount = 30m, CreatedAt = DateTime.UtcNow
        });
        var after = await GetBalancesAsync(trip.Id);

        Assert.Equal((trip.Id, trip.Name, trip.Currency), (before!.TripId, before.TripName, before.Currency));
        Assert.Equal([new(a.Id, "Ana Test", 60m), new(b.Id, "Bob Test", -30m), new(c.Id, "Cora Test", -30m)],
            before.Members);
        Assert.Equal([30m, 0m, -30m], after!.Members.Select(member => member.Amount));
        Assert.Equal([new DebtTransfer(c.Id, a.Id, 30m)], after.Transfers);
    }

    [Fact]
    public async Task GetBalances_WithUnevenSharesStillSumToZero()
    {
        var (trip, a, b, c) = await SeedAsync();
        await AddExpenseAsync(trip, a, (a, 33.34m), (b, 33.33m), (c, 33.33m));

        var balances = await GetBalancesAsync(trip.Id);

        Assert.Equal([66.66m, -33.33m, -33.33m], balances!.Members.Select(member => member.Amount));
        Assert.Equal(0m, balances.Members.Sum(member => member.Amount));
        Assert.Equal(66.66m, balances.Transfers.Sum(transfer => transfer.Amount));
    }

    [Fact]
    public async Task GetBalances_IncludesMembersWithoutMoneyAndIgnoresOtherTrips()
    {
        var (trip, a, b, c) = await SeedAsync();
        var other = await _database.AddTripAsync(a, b);
        await AddExpenseAsync(other, a, (b, 10m));

        var balances = await GetBalancesAsync(trip.Id);

        Assert.Equal([a.Id, b.Id, c.Id], balances!.Members.Select(member => member.UserId));
        Assert.All(balances.Members, member => Assert.Equal(0m, member.Amount));
        Assert.Empty(balances.Transfers);
    }

    [Fact]
    public async Task GetBalances_OfAnUnknownTripIsNull()
    {
        Assert.Null(await GetBalancesAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetBalances_AfterASettledExpenseIsDeletedReversesTheTransfer()
    {
        var (trip, a, b, _) = await SeedAsync();
        await AddExpenseAsync(trip, a, (a, 30m), (b, 30m));
        await using (var context = _database.CreateContext())
        {
            var settlements = new SettlementService(context, NewService(context));
            var settled = await settlements.AddSettlement(
                new SettlementAddModel { TripId = trip.Id, FromUserId = b.Id, ToUserId = a.Id, Amount = 30m });
            Assert.True(settled.Succeeded, settled.Error);
            context.Remove(context.Set<Expense>().Single());
            await context.SaveChangesAsync();
        }

        var balances = await GetBalancesAsync(trip.Id);

        Assert.Equal([new DebtTransfer(a.Id, b.Id, 30m)], balances!.Transfers);
    }

    public void Dispose() => _database.Dispose();

    public static BalanceService NewService(WebAppDatabaseContext context) =>
        new(context, new TripMemberService(context, new UserService(context)), new DebtSimplifier());

    private async Task<TripBalances?> GetBalancesAsync(Guid tripId)
    {
        await using var context = _database.CreateContext();
        return await NewService(context).GetBalances(tripId);
    }

    private async Task<(Trip Trip, User A, User B, User C)> SeedAsync()
    {
        var a = await _database.AddUserAsync("Ana");
        var b = await _database.AddUserAsync("Bob");
        var c = await _database.AddUserAsync("Cora");
        return (await _database.AddTripAsync(a, b, c), a, b, c);
    }

    private Task AddExpenseAsync(Trip trip, User payer, params (User User, decimal Amount)[] shares) =>
        AddAsync(new Expense
        {
            TripId = trip.Id,
            PaidByUserId = payer.Id,
            Description = "Cina",
            Amount = shares.Sum(share => share.Amount),
            Date = trip.StartDate,
            SplitType = SplitType.Exact,
            Shares = shares.Select(share => new ExpenseShare { UserId = share.User.Id, Amount = share.Amount }).ToList()
        });

    private async Task AddAsync(object entity)
    {
        await using var context = _database.CreateContext();
        context.Add(entity);
        await context.SaveChangesAsync();
    }
}
