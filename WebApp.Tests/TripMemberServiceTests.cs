using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public sealed class TripMemberServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddMember_AddsUserToTrip()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();

        var result = await NewService(context).AddMember(trip.Id, ana.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(1, await CountMembersAsync());
    }

    [Fact]
    public async Task AddMember_RejectsDuplicate()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync(ana);
        await using var context = _database.CreateContext();

        var result = await NewService(context).AddMember(trip.Id, ana.Id);

        Assert.False(result.Succeeded);
        Assert.False(result.IsNotFound);
        Assert.NotNull(result.Error);
        Assert.Equal(1, await CountMembersAsync());
    }

    [Fact]
    public async Task AddMember_FailsWhenUserIsAddedBetweenCheckAndSave()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        // Another request adds the same member after the duplicate check, so only the primary key can stop this one.
        context.SavingChanges += (_, _) =>
        {
            using var other = _database.CreateContext();
            other.Add(new TripMember { TripId = trip.Id, UserId = ana.Id });
            other.SaveChanges();
        };

        var result = await NewService(context).AddMember(trip.Id, ana.Id);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.Equal(1, await CountMembersAsync());
    }

    [Fact]
    public async Task AddMember_ReturnsNotFoundForUnknownTripOrUser()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var service = NewService(context);

        Assert.True((await service.AddMember(Guid.NewGuid(), ana.Id)).IsNotFound);
        Assert.True((await service.AddMember(trip.Id, Guid.NewGuid())).IsNotFound);
        Assert.Equal(0, await CountMembersAsync());
    }

    [Fact]
    public async Task RemoveMember_RejectsPayer()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync(ana);
        await SeedAsync(NewExpense(trip, ana));

        await AssertRemovalRejectedAsync(trip, ana);
    }

    [Fact]
    public async Task RemoveMember_RejectsShareParticipant()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);
        var expense = NewExpense(trip, ana);
        expense.Shares.Add(new ExpenseShare { UserId = bob.Id, Amount = 10m });
        await SeedAsync(expense);

        await AssertRemovalRejectedAsync(trip, bob);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemoveMember_RejectsSettlementParticipant(bool removeSender)
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);
        await SeedAsync(NewSettlement(trip, ana, bob));

        await AssertRemovalRejectedAsync(trip, removeSender ? ana : bob);
    }

    [Fact]
    public async Task RemoveMember_RemovesUnusedMember()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);
        // What Ana did in another trip does not keep her in this one.
        var otherTrip = await _database.AddTripAsync(ana, bob);
        var expense = NewExpense(otherTrip, ana);
        expense.Shares.Add(new ExpenseShare { UserId = ana.Id, Amount = 10m });
        await SeedAsync(expense);
        await SeedAsync(NewSettlement(otherTrip, ana, bob));
        await using var context = _database.CreateContext();

        var result = await NewService(context).RemoveMember(trip.Id, ana.Id);

        Assert.True(result.Succeeded);
        await using var check = _database.CreateContext();
        Assert.False(await check.Set<TripMember>().AnyAsync(m => m.TripId == trip.Id && m.UserId == ana.Id));
        Assert.Equal(3, await CountMembersAsync());
    }

    [Fact]
    public async Task RemoveMember_ReturnsNotFoundForNonMember()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();

        var result = await NewService(context).RemoveMember(trip.Id, ana.Id);

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task GetMembersAndGetAvailableUsers_SplitUsersInUserOrder()
    {
        var zoe = await _database.AddUserAsync("Zoe");
        var dan = await _database.AddUserAsync("Dan");
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(zoe, ana);
        await using var context = _database.CreateContext();
        var service = NewService(context);

        var members = await service.GetMembers(trip.Id);
        var available = await service.GetAvailableUsers(trip.Id);

        Assert.Equal([ana.Id, zoe.Id], members.Select(user => user.Id));
        Assert.Equal([bob.Id, dan.Id], available.Select(user => user.Id));
    }

    public void Dispose() => _database.Dispose();

    private static TripMemberService NewService(WebAppDatabaseContext context) =>
        new(context, new UserService(context));

    private static Expense NewExpense(Trip trip, User payer) => new()
    {
        TripId = trip.Id, PaidByUserId = payer.Id, Description = "Cina", Amount = 10m,
        Date = trip.StartDate, SplitType = SplitType.Equal
    };

    private static Settlement NewSettlement(Trip trip, User from, User to) => new()
    {
        TripId = trip.Id, FromUserId = from.Id, ToUserId = to.Id, Amount = 10m, CreatedAt = DateTime.UtcNow
    };

    private async Task SeedAsync(object entity)
    {
        await using var context = _database.CreateContext();
        context.Add(entity);
        await context.SaveChangesAsync();
    }

    private async Task AssertRemovalRejectedAsync(Trip trip, User user)
    {
        await using var context = _database.CreateContext();

        var result = await NewService(context).RemoveMember(trip.Id, user.Id);

        Assert.False(result.Succeeded);
        Assert.False(result.IsNotFound);
        Assert.NotNull(result.Error);
        await using var check = _database.CreateContext();
        Assert.True(await check.Set<TripMember>().AnyAsync(m => m.TripId == trip.Id && m.UserId == user.Id));
    }

    private async Task<int> CountMembersAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Set<TripMember>().CountAsync();
    }
}
