using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public sealed class SettlementServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddSettlement_StoresAProposedPayment()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var started = DateTime.UtcNow;

        var result = await RunAsync(service => service.AddSettlement(Proposal(trip, bob, ana)));

        Assert.True(result.Succeeded);
        var record = Assert.Single(await GetAsync(trip.Id));
        Assert.Equal(("Bob Test", "Ana Test", 30m), (record.FromName, record.ToName, record.Amount));
        Assert.Equal(DateTimeKind.Local, record.CreatedAt.Kind);
        Assert.InRange(record.CreatedAt.ToUniversalTime(), started, DateTime.UtcNow);
    }

    [Fact]
    public async Task AddSettlement_SecondIdenticalPaymentFails()
    {
        var (trip, ana, bob) = await SeedDebtAsync();

        await RunAsync(service => service.AddSettlement(Proposal(trip, bob, ana)));
        var second = await RunAsync(service => service.AddSettlement(Proposal(trip, bob, ana)));

        Assert.False(second.Succeeded);
        Assert.False(second.IsNotFound);
        Assert.Contains("achitată", second.Error);
        Assert.Single(await GetAsync(trip.Id));
    }

    [Theory]
    [InlineData("29.99")]
    [InlineData("30.01")]
    [InlineData("30.001")]
    [InlineData("0")]
    [InlineData("-30")]
    public async Task AddSettlement_RejectsAmountDifferentFromProposal(string amount)
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var settlement = Proposal(trip, bob, ana);
        settlement.Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        await AssertRefusedAsync(settlement);
    }

    [Fact]
    public async Task AddSettlement_RejectsTheReversedOrASelfPayment()
    {
        var (trip, ana, bob) = await SeedDebtAsync();

        await AssertRefusedAsync(Proposal(trip, ana, bob));
        await AssertRefusedAsync(Proposal(trip, bob, bob));
    }

    [Fact]
    public async Task AddSettlement_OfAnUnknownTripIsNotFound()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var settlement = Proposal(trip, bob, ana);
        settlement.TripId = Guid.NewGuid();

        var result = await RunAsync(service => service.AddSettlement(settlement));

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task DeleteSettlement_RestoresDebt()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        await RunAsync(service => service.AddSettlement(Proposal(trip, bob, ana)));
        var record = Assert.Single(await GetAsync(trip.Id));

        var result = await RunAsync(service => service.DeleteSettlement(record.Id));

        Assert.True(result.Succeeded);
        Assert.Empty(await GetAsync(trip.Id));
        await using var context = _database.CreateContext();
        var balances = await BalanceServiceTests.NewService(context).GetBalances(trip.Id);
        Assert.Equal([new DebtTransfer(bob.Id, ana.Id, 30m)], balances!.Transfers);
    }

    [Fact]
    public async Task DeleteSettlement_OfAnUnknownIdIsNotFound()
    {
        var result = await RunAsync(service => service.DeleteSettlement(Guid.NewGuid()));

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task GetSettlements_ListsTheNewestFirstForTheTripOnly()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var other = await _database.AddTripAsync(ana, bob);
        await using (var context = _database.CreateContext())
        {
            context.AddRange(
                Stored(trip, bob, ana, 1m, 1), Stored(trip, bob, ana, 3m, 3), Stored(trip, bob, ana, 2m, 2),
                Stored(other, bob, ana, 9m, 4));
            await context.SaveChangesAsync();
        }

        var records = await GetAsync(trip.Id);

        Assert.Equal([3m, 2m, 1m], records.Select(record => record.Amount));
    }

    // The column holds UTC and SQLite returns it without a kind. The page shows the time of the server.
    [Fact]
    public async Task GetSettlements_GivesTheStoredUtcTimeAsLocalTime()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var stored = Stored(trip, bob, ana, 1m, 1);
        await using (var context = _database.CreateContext())
        {
            context.Add(stored);
            await context.SaveChangesAsync();
        }

        var record = Assert.Single(await GetAsync(trip.Id));

        Assert.Equal((stored.CreatedAt.ToLocalTime(), DateTimeKind.Local), (record.CreatedAt, record.CreatedAt.Kind));
    }

    public void Dispose() => _database.Dispose();

    private static Settlement Stored(Trip trip, User from, User to, decimal amount, int day) => new()
    {
        TripId = trip.Id,
        FromUserId = from.Id,
        ToUserId = to.Id,
        Amount = amount,
        CreatedAt = new DateTime(2027, 7, day, 12, 0, 0, DateTimeKind.Utc)
    };

    private static SettlementAddModel Proposal(Trip trip, User from, User to) =>
        new() { TripId = trip.Id, FromUserId = from.Id, ToUserId = to.Id, Amount = 30m };

    // Ana paid 60 for herself and Bob, so Bob owes her 30.
    private async Task<(Trip Trip, User Ana, User Bob)> SeedDebtAsync()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);

        await using var context = _database.CreateContext();
        context.Add(new Expense
        {
            TripId = trip.Id,
            PaidByUserId = ana.Id,
            Description = "Cina",
            Amount = 60m,
            Date = trip.StartDate,
            SplitType = SplitType.Equal,
            Shares = [new ExpenseShare { UserId = ana.Id, Amount = 30m }, new ExpenseShare { UserId = bob.Id, Amount = 30m }]
        });
        await context.SaveChangesAsync();
        return (trip, ana, bob);
    }

    private async Task AssertRefusedAsync(SettlementAddModel settlement)
    {
        var result = await RunAsync(service => service.AddSettlement(settlement));

        Assert.False(result.Succeeded);
        Assert.False(result.IsNotFound);
        Assert.NotNull(result.Error);
        await using var context = _database.CreateContext();
        Assert.False(await context.Set<Settlement>().AnyAsync());
    }

    private async Task<List<SettlementRecord>> GetAsync(Guid tripId)
    {
        await using var context = _database.CreateContext();
        return await NewService(context).GetSettlements(tripId);
    }

    private async Task<OperationResult> RunAsync(Func<SettlementService, Task<OperationResult>> action)
    {
        await using var context = _database.CreateContext();
        return await action(NewService(context));
    }

    private static SettlementService NewService(WebAppDatabaseContext context) =>
        new(context, BalanceServiceTests.NewService(context));
}
