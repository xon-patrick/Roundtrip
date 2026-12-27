using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

// The trip of TestDatabase runs from 2027-07-01 to 2027-07-10.
public sealed class TripEventServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddEvent_AcceptsLastDayEvening()
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id, new DateTime(2027, 7, 10, 23, 0, 0));
        form.Title = " Cina ";
        form.Location = " Trastevere ";
        form.EstimatedCost = 20.5m;

        var result = await new TripEventService(context).AddEvent(form);

        Assert.True(result.Succeeded);
        var entry = await SingleEventAsync();
        Assert.Equal((trip.Id, "Cina", "Trastevere", form.StartsAt!.Value, 20.5m),
            (entry.TripId, entry.Title, entry.Location, entry.StartsAt, entry.EstimatedCost));
    }

    [Fact]
    public async Task AddEvent_AcceptsFirstDayMidnight()
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();

        var result = await new TripEventService(context).AddEvent(NewForm(trip.Id, new DateTime(2027, 7, 1)));

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("2027-07-11T00:00")]
    [InlineData("2027-06-30T23:59")]
    public async Task AddEvent_RejectsOutsideTrip(string startsAt)
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id, DateTime.Parse(startsAt, System.Globalization.CultureInfo.InvariantCulture));

        var result = await new TripEventService(context).AddEvent(form);

        Assert.False(result.Succeeded);
        Assert.Contains("01.07.2027 - 10.07.2027", result.Error);
        Assert.False(await context.Set<TripEvent>().AnyAsync());
    }

    // PostgreSQL refuses a UTC value in a column without time zone.
    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    public async Task AddEvent_SavesTheWallClockTimeWithoutZone(DateTimeKind kind)
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var startsAt = new DateTime(2027, 7, 2, 18, 30, 0, kind);

        await new TripEventService(context).AddEvent(NewForm(trip.Id, startsAt));

        var saved = context.ChangeTracker.Entries<TripEvent>().Single().Entity.StartsAt;
        Assert.Equal((startsAt, DateTimeKind.Unspecified), (saved, saved.Kind));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("10.001")]
    [InlineData("10000000000")]
    public async Task AddEvent_RejectsInvalidCost(string cost)
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.EstimatedCost = decimal.Parse(cost, System.Globalization.CultureInfo.InvariantCulture);

        var result = await new TripEventService(context).AddEvent(form);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.False(await context.Set<TripEvent>().AnyAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("9999999999.99")]
    public async Task AddEvent_AcceptsCostLimits(string? cost)
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id);
        form.EstimatedCost = cost == null
            ? null
            : decimal.Parse(cost, System.Globalization.CultureInfo.InvariantCulture);

        var result = await new TripEventService(context).AddEvent(form);

        Assert.True(result.Succeeded);
        Assert.Equal(form.EstimatedCost, (await SingleEventAsync()).EstimatedCost);
    }

    [Fact]
    public async Task AddEvent_RejectsMissingValues()
    {
        var trip = await _database.AddTripAsync();
        await using var context = _database.CreateContext();
        var service = new TripEventService(context);
        var noTitle = NewForm(trip.Id);
        noTitle.Title = "  ";
        var noLocation = NewForm(trip.Id);
        noLocation.Location = new string('a', 256);
        var noTime = NewForm(trip.Id);
        noTime.StartsAt = null;

        foreach (var form in new[] { noTitle, noLocation, noTime })
        {
            Assert.NotNull((await service.AddEvent(form)).Error);
        }

        Assert.False(await context.Set<TripEvent>().AnyAsync());
    }

    [Fact]
    public async Task GetEvents_SumsEstimatedCosts()
    {
        var trip = await _database.AddTripAsync();
        await AddEventAsync(trip.Id, "C", new DateTime(2027, 7, 3, 10, 0, 0), 30m);
        await AddEventAsync(trip.Id, "B", new DateTime(2027, 7, 2, 10, 0, 0), null);
        await AddEventAsync(trip.Id, "A", new DateTime(2027, 7, 3, 10, 0, 0), 20m);
        await using var context = _database.CreateContext();

        var events = await new TripEventService(context).GetEvents(trip.Id);

        Assert.NotNull(events);
        Assert.Equal((trip.Id, trip.Name, "EUR", 50m),
            (events.TripId, events.TripName, events.Currency, events.TotalEstimatedCost));
        Assert.Equal(["B", "A", "C"], events.Events.Select(e => e.Title));
    }

    [Fact]
    public async Task Forms_ProposeTheFirstDayAtNoonOrReturnTheStoredValues()
    {
        var trip = await _database.AddTripAsync();
        var id = await AddEventAsync(trip.Id, "Muzeu", new DateTime(2027, 7, 4, 9, 15, 0), 12.5m);
        await using var context = _database.CreateContext();
        var service = new TripEventService(context);

        var create = await service.GetCreateForm(trip.Id);
        var edit = await service.GetEditForm(id);

        Assert.Equal((trip.Id, new DateTime(2027, 7, 1, 12, 0, 0)), (create!.TripId, create.StartsAt!.Value));
        Assert.Equal((id, trip.Id, "Muzeu", "Roma", new DateTime(2027, 7, 4, 9, 15, 0), 12.5m),
            (edit!.Id, edit.TripId, edit.Title, edit.Location, edit.StartsAt!.Value, edit.EstimatedCost));
    }

    [Fact]
    public async Task UpdateEvent_UsesTheStoredTrip()
    {
        var trip = await _database.AddTripAsync();
        var other = await _database.AddTripAsync();
        var id = await AddEventAsync(trip.Id, "Muzeu", new DateTime(2027, 7, 4, 9, 0, 0), null);
        await using var context = _database.CreateContext();
        var form = NewForm(other.Id, new DateTime(2027, 7, 5, 10, 0, 0));
        form.Id = id;

        var result = await new TripEventService(context).UpdateEvent(form);

        Assert.True(result.Succeeded);
        Assert.Equal(trip.Id, form.TripId);
        var entry = await SingleEventAsync();
        Assert.Equal((trip.Id, form.Title, form.StartsAt!.Value), (entry.TripId, entry.Title, entry.StartsAt));
    }

    [Fact]
    public async Task UpdateEvent_RejectsOutsideTripAndChangesNothing()
    {
        var trip = await _database.AddTripAsync();
        var id = await AddEventAsync(trip.Id, "Muzeu", new DateTime(2027, 7, 4, 9, 0, 0), null);
        await using var context = _database.CreateContext();
        var form = NewForm(trip.Id, new DateTime(2027, 7, 11, 9, 0, 0));
        form.Id = id;

        var result = await new TripEventService(context).UpdateEvent(form);

        Assert.False(result.Succeeded);
        Assert.Equal("Muzeu", (await SingleEventAsync()).Title);
    }

    [Fact]
    public async Task DeleteEvent_RemovesTheEvent()
    {
        var trip = await _database.AddTripAsync();
        var id = await AddEventAsync(trip.Id, "Muzeu", new DateTime(2027, 7, 4, 9, 0, 0), null);
        await using var context = _database.CreateContext();

        var result = await new TripEventService(context).DeleteEvent(id);

        Assert.True(result.Succeeded);
        Assert.False(await context.Set<TripEvent>().AnyAsync());
    }

    [Fact]
    public async Task UnknownTripOrEvent_IsNotFound()
    {
        await using var context = _database.CreateContext();
        var service = new TripEventService(context);
        var form = NewForm(Guid.NewGuid());
        form.Id = Guid.NewGuid();

        Assert.Null(await service.GetEvents(Guid.NewGuid()));
        Assert.Null(await service.GetCreateForm(Guid.NewGuid()));
        Assert.Null(await service.GetEditForm(Guid.NewGuid()));
        Assert.True((await service.AddEvent(form)).IsNotFound);
        Assert.True((await service.UpdateEvent(form)).IsNotFound);
        Assert.True((await service.DeleteEvent(Guid.NewGuid())).IsNotFound);
    }

    [Theory]
    [InlineData("2027-07-02", "2027-07-10")]
    [InlineData("2027-07-01", "2027-07-09")]
    public async Task UpdateTrip_RejectsDatesExcludingEvent(string start, string end)
    {
        var trip = await _database.AddTripAsync();
        await AddEventAsync(trip.Id, "Sosire", new DateTime(2027, 7, 1, 23, 0, 0), null);
        await AddEventAsync(trip.Id, "Plecare", new DateTime(2027, 7, 10, 0, 0, 0), null);
        await using var context = _database.CreateContext();
        var form = TripForm(trip.Id, start, end);
        form.Name = "Alt nume";

        var result = await NewTripService(context).UpdateTrip(form);

        Assert.False(result.Succeeded);
        Assert.Contains("eveniment", result.Error);
        await using var check = _database.CreateContext();
        var stored = await check.Set<Trip>().SingleAsync();
        Assert.Equal((trip.Name, trip.StartDate, trip.EndDate), (stored.Name, stored.StartDate, stored.EndDate));
    }

    [Fact]
    public async Task UpdateTrip_AllowsDatesStillCoveringEvents()
    {
        var trip = await _database.AddTripAsync();
        await AddEventAsync(trip.Id, "Sosire", new DateTime(2027, 7, 2, 0, 0, 0), null);
        await AddEventAsync(trip.Id, "Plecare", new DateTime(2027, 7, 5, 23, 59, 0), null);
        await using var context = _database.CreateContext();

        var result = await NewTripService(context).UpdateTrip(TripForm(trip.Id, "2027-07-02", "2027-07-05"));

        Assert.True(result.Succeeded);
    }

    public void Dispose() => _database.Dispose();

    private static TripService NewTripService(WebAppDatabaseContext context) =>
        new(context, new TripMemberService(context, new UserService(context)));

    private static TripFormModel TripForm(Guid id, string start, string end) => new()
    {
        Id = id,
        Name = "Vacanta",
        Destination = "Roma",
        StartDate = DateOnly.ParseExact(start, "yyyy-MM-dd"),
        EndDate = DateOnly.ParseExact(end, "yyyy-MM-dd"),
        Currency = "EUR"
    };

    private static TripEventFormModel NewForm(Guid tripId, DateTime? startsAt = null) => new()
    {
        TripId = tripId,
        Title = "Tur ghidat",
        Location = "Forum",
        StartsAt = startsAt ?? new DateTime(2027, 7, 2, 10, 0, 0)
    };

    private async Task<Guid> AddEventAsync(Guid tripId, string title, DateTime startsAt, decimal? cost)
    {
        var entry = new TripEvent
        {
            TripId = tripId, Title = title, Location = "Roma", StartsAt = startsAt, EstimatedCost = cost
        };
        await using var context = _database.CreateContext();
        context.Add(entry);
        await context.SaveChangesAsync();
        return entry.Id;
    }

    private async Task<TripEvent> SingleEventAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Set<TripEvent>().SingleAsync();
    }
}
