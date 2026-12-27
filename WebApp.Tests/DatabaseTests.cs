using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;

namespace WebApp.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task DeletingTrip_DeletesItsData()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);
        await using (var context = _database.CreateContext())
        {
            var expense = NewExpense(trip.Id, ana.Id);
            context.Add(expense);
            context.Add(new ExpenseShare { ExpenseId = expense.Id, UserId = bob.Id, Amount = 10m });
            context.Add(new TripEvent
            {
                Id = Guid.NewGuid(),
                TripId = trip.Id,
                Title = "Muzeu",
                Location = "Centru",
                StartsAt = new DateTime(2027, 7, 2, 10, 0, 0)
            });
            context.Add(NewSettlement(trip.Id, bob.Id, ana.Id));
            await context.SaveChangesAsync();
        }

        // A fresh context tracks no children, so the database itself has to cascade.
        await using (var context = _database.CreateContext())
        {
            context.Remove(await context.Set<Trip>().SingleAsync());
            await context.SaveChangesAsync();
        }

        await using var result = _database.CreateContext();
        Assert.Equal(0, await result.Set<Trip>().CountAsync());
        Assert.Equal(0, await result.Set<TripMember>().CountAsync());
        Assert.Equal(0, await result.Set<Expense>().CountAsync());
        Assert.Equal(0, await result.Set<ExpenseShare>().CountAsync());
        Assert.Equal(0, await result.Set<TripEvent>().CountAsync());
        Assert.Equal(0, await result.Set<Settlement>().CountAsync());
        Assert.Equal(2, await result.Set<User>().CountAsync());
    }

    [Theory]
    [InlineData("member")]
    [InlineData("payer")]
    [InlineData("share")]
    [InlineData("settlement sender")]
    [InlineData("settlement receiver")]
    public async Task DeletingReferencedUser_Throws(string reference)
    {
        var referenced = await _database.AddUserAsync("Ana");
        var other = await _database.AddUserAsync("Bob");
        // The trip has no members unless the case asks for one, so each case has exactly one link to the user.
        var trip = await _database.AddTripAsync(reference == "member" ? [referenced] : []);
        await using (var context = _database.CreateContext())
        {
            switch (reference)
            {
                case "payer":
                    context.Add(NewExpense(trip.Id, referenced.Id));
                    break;
                case "share":
                    var expense = NewExpense(trip.Id, other.Id);
                    context.Add(expense);
                    context.Add(new ExpenseShare { ExpenseId = expense.Id, UserId = referenced.Id, Amount = 10m });
                    break;
                case "settlement sender":
                    context.Add(NewSettlement(trip.Id, referenced.Id, other.Id));
                    break;
                case "settlement receiver":
                    context.Add(NewSettlement(trip.Id, other.Id, referenced.Id));
                    break;
            }

            await context.SaveChangesAsync();
        }

        await using var deletion = _database.CreateContext();
        deletion.Remove(await deletion.Set<User>().SingleAsync(user => user.Id == referenced.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => deletion.SaveChangesAsync());
    }

    public void Dispose() => _database.Dispose();

    private static Expense NewExpense(Guid tripId, Guid payerId) => new()
    {
        Id = Guid.NewGuid(),
        TripId = tripId,
        PaidByUserId = payerId,
        Description = "Cina",
        Amount = 10m,
        Date = new DateOnly(2027, 7, 2),
        SplitType = SplitType.Equal
    };

    private static Settlement NewSettlement(Guid tripId, Guid fromUserId, Guid toUserId) => new()
    {
        Id = Guid.NewGuid(),
        TripId = tripId,
        FromUserId = fromUserId,
        ToUserId = toUserId,
        Amount = 5m,
        CreatedAt = DateTime.UtcNow
    };
}
