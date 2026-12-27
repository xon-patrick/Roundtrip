using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;

namespace WebApp.Tests;

/// <summary>SQLite in-memory database. It lives as long as the single connection stays open.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<WebAppDatabaseContext> _options;

    public TestDatabase()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<WebAppDatabaseContext>().UseSqlite(_connection).Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public SqliteConnection Connection => _connection;

    public WebAppDatabaseContext CreateContext() => new(_options);

    public async Task<User> AddUserAsync(string firstName)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = "Test",
            Email = $"{Guid.NewGuid():N}@test.ro"
        };

        await using var context = CreateContext();
        context.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    public async Task<Trip> AddTripAsync(params User[] members)
    {
        var trip = new Trip
        {
            Id = Guid.NewGuid(),
            Name = "Vacanta",
            Destination = "Roma",
            StartDate = new DateOnly(2027, 7, 1),
            EndDate = new DateOnly(2027, 7, 10),
            Currency = "EUR"
        };

        await using var context = CreateContext();
        context.Add(trip);
        context.AddRange(members.Select(member => new TripMember { TripId = trip.Id, UserId = member.Id }));
        await context.SaveChangesAsync();
        return trip;
    }

    public void Dispose() => _connection.Dispose();
}
