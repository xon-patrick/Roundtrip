using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public sealed class TripServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddTrip_RejectsEndBeforeStart()
    {
        await using var context = _database.CreateContext();
        var form = NewForm();
        form.EndDate = new DateOnly(2027, 6, 30);

        var result = await NewService(context).AddTrip(form);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.False(await context.Set<Trip>().AnyAsync());
    }

    [Fact]
    public async Task AddTrip_AllowsSingleDay()
    {
        await using var context = _database.CreateContext();
        var form = NewForm();
        form.Name = " Weekend ";
        form.Destination = " Cluj ";
        form.EndDate = form.StartDate;

        var result = await NewService(context).AddTrip(form);

        Assert.True(result.Succeeded);
        var trip = await SingleTripAsync();
        Assert.Equal(result.Value, trip.Id);
        Assert.Equal(("Weekend", "Cluj", "RON"), (trip.Name, trip.Destination, trip.Currency));
        Assert.Equal(trip.StartDate, trip.EndDate);
    }

    [Fact]
    public async Task AddTrip_RejectsUnknownCurrency()
    {
        await using var context = _database.CreateContext();
        var form = NewForm();
        form.Currency = "CHF";

        var result = await NewService(context).AddTrip(form);

        Assert.False(result.Succeeded);
        Assert.False(await context.Set<Trip>().AnyAsync());
    }

    [Fact]
    public async Task UpdateTrip_RejectsCurrencyChangeAfterExpense()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync(ana);
        await AddExpenseAsync(trip, ana);
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.Currency = "USD";

        var result = await NewService(context).UpdateTrip(form);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.Equal("EUR", (await SingleTripAsync()).Currency);
    }

    [Fact]
    public async Task UpdateTrip_RejectsCurrencyChangeAfterSettlement()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana, bob);
        await using (var seed = _database.CreateContext())
        {
            seed.Add(new Settlement
            {
                TripId = trip.Id, FromUserId = ana.Id, ToUserId = bob.Id, Amount = 10m, CreatedAt = DateTime.UtcNow
            });
            await seed.SaveChangesAsync();
        }

        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.Currency = "USD";

        var result = await NewService(context).UpdateTrip(form);

        Assert.False(result.Succeeded);
        Assert.Equal("EUR", (await SingleTripAsync()).Currency);
    }

    [Fact]
    public async Task UpdateTrip_AllowsOtherChangesAfterExpense()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync(ana);
        await AddExpenseAsync(trip, ana);
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.Name = "Alt nume";
        form.Currency = "EUR";

        var result = await NewService(context).UpdateTrip(form);

        Assert.True(result.Succeeded);
        Assert.Equal("Alt nume", (await SingleTripAsync()).Name);
    }

    [Fact]
    public async Task UpdateTrip_AllowsCurrencyChangeWithoutExpensesOrSettlements()
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();

        var result = await NewService(context).UpdateTrip(NewForm(trip.Id));

        Assert.True(result.Succeeded);
        Assert.Equal("RON", (await SingleTripAsync()).Currency);
    }

    [Fact]
    public async Task UpdateTrip_RejectsEndBeforeStart()
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.EndDate = new DateOnly(2027, 6, 30);

        var result = await NewService(context).UpdateTrip(form);

        Assert.False(result.Succeeded);
        Assert.Equal(trip.EndDate, (await SingleTripAsync()).EndDate);
    }

    [Fact]
    public async Task UpdateTripAndDeleteTrip_ReturnNotFoundForUnknownId()
    {
        await using var context = _database.CreateContext();
        var service = NewService(context);

        Assert.True((await service.UpdateTrip(NewForm(Guid.NewGuid()))).IsNotFound);
        Assert.True((await service.DeleteTrip(Guid.NewGuid())).IsNotFound);
    }

    [Fact]
    public async Task DeleteTrip_RemovesTripWithExpenses()
    {
        var ana = await _database.AddUserAsync("Ana");
        var trip = await _database.AddTripAsync(ana);
        await AddExpenseAsync(trip, ana);
        await using var context = _database.CreateContext();

        var result = await NewService(context).DeleteTrip(trip.Id);

        Assert.True(result.Succeeded);
        await using var check = _database.CreateContext();
        Assert.False(await check.Set<Trip>().AnyAsync());
        Assert.False(await check.Set<Expense>().AnyAsync());
    }

    [Fact]
    public async Task GetTrips_ReturnsLatestStartDateFirstWithMemberCount()
    {
        var ana = await _database.AddUserAsync("Ana");
        await _database.AddTripAsync(ana);
        await using var context = _database.CreateContext();
        var service = NewService(context);
        var later = NewForm();
        later.Name = "Mai târziu";
        later.StartDate = new DateOnly(2027, 8, 1);
        later.EndDate = new DateOnly(2027, 8, 2);
        await service.AddTrip(later);

        var trips = await service.GetTrips();

        Assert.Equal(["Mai târziu", "Vacanta"], trips.Select(trip => trip.Name));
        Assert.Equal([0, 1], trips.Select(trip => trip.MemberCount));
    }

    [Fact]
    public async Task GetTripAndGetTripForm_ReturnStoredValuesOrNull()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        var trip = await _database.AddTripAsync(ana);
        await using var context = _database.CreateContext();
        var service = NewService(context);

        var details = await service.GetTrip(trip.Id);
        var form = await service.GetTripForm(trip.Id);

        Assert.NotNull(details);
        Assert.Equal((trip.Name, trip.Currency, 1),
            (details.Trip.Name, details.Trip.Currency, details.Trip.MemberCount));
        Assert.Equal([ana.Id], details.Members.Select(user => user.Id));
        Assert.Equal([bob.Id], details.AvailableUsers.Select(user => user.Id));
        Assert.NotNull(form);
        Assert.Equal((trip.Id, trip.Name, trip.Destination, trip.Currency),
            (form.Id, form.Name, form.Destination, form.Currency));
        Assert.Equal((trip.StartDate, trip.EndDate), (form.StartDate, form.EndDate));
        Assert.Null(await service.GetTrip(Guid.NewGuid()));
        Assert.Null(await service.GetTripForm(Guid.NewGuid()));
    }

    public void Dispose() => _database.Dispose();

    private static TripService NewService(WebAppDatabaseContext context) =>
        new(context, new TripMemberService(context, new UserService(context)));

    private static TripFormModel NewForm(Guid id = default) => new()
    {
        Id = id,
        Name = "Vacanta",
        Destination = "Roma",
        StartDate = new DateOnly(2027, 7, 1),
        EndDate = new DateOnly(2027, 7, 10),
        Currency = "RON"
    };

    private async Task AddExpenseAsync(Trip trip, User payer)
    {
        await using var context = _database.CreateContext();
        context.Add(new Expense
        {
            TripId = trip.Id, PaidByUserId = payer.Id, Description = "Cina", Amount = 10m,
            Date = trip.StartDate, SplitType = SplitType.Equal
        });
        await context.SaveChangesAsync();
    }

    private async Task<Trip> SingleTripAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Set<Trip>().SingleAsync();
    }
}
