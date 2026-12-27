using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Implementations;

namespace WebApp.Tests;

public sealed class UserServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    [Fact]
    public async Task AddUser_NormalizesEmail()
    {
        await using var context = _database.CreateContext();

        var result = await new UserService(context).AddUser(NewForm(" Ana@Test.RO ", " Ana ", " Pop "));

        Assert.True(result.Succeeded);
        var user = await SingleUserAsync();
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("ana@test.ro", user.Email);
        Assert.Equal("Ana", user.FirstName);
        Assert.Equal("Pop", user.LastName);
    }

    [Fact]
    public async Task AddUser_RejectsDuplicateEmailIgnoringCase()
    {
        await using var context = _database.CreateContext();
        var service = new UserService(context);
        await service.AddUser(NewForm("ana@test.ro"));

        var result = await service.AddUser(NewForm(" ANA@Test.ro "));

        Assert.False(result.Succeeded);
        Assert.False(result.IsNotFound);
        Assert.NotNull(result.Error);
        await SingleUserAsync();
    }

    [Fact]
    public async Task AddUser_FailsWhenEmailIsTakenBetweenCheckAndSave()
    {
        await using var context = _database.CreateContext();
        // Another request saves the same email after the duplicate check, so only the unique index can stop this one.
        context.SavingChanges += (_, _) =>
        {
            using var other = _database.CreateContext();
            other.Add(new User { FirstName = "Alt", LastName = "Test", Email = "ana@test.ro" });
            other.SaveChanges();
        };

        var result = await new UserService(context).AddUser(NewForm("ana@test.ro"));

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.Equal("Alt", (await SingleUserAsync()).FirstName);
    }

    [Fact]
    public async Task UpdateUser_KeepsOwnEmail()
    {
        var ana = await _database.AddUserAsync("Ana");
        await using var context = _database.CreateContext();
        var form = NewForm(ana.Email.ToUpperInvariant(), "Ioana", "Pop");
        form.Id = ana.Id;

        var result = await new UserService(context).UpdateUser(form);

        Assert.True(result.Succeeded);
        var user = await SingleUserAsync();
        Assert.Equal("Ioana", user.FirstName);
        Assert.Equal("Pop", user.LastName);
        Assert.Equal(ana.Email, user.Email);
    }

    [Fact]
    public async Task UpdateUser_RejectsEmailOfAnotherUser()
    {
        var ana = await _database.AddUserAsync("Ana");
        var bob = await _database.AddUserAsync("Bob");
        await using var context = _database.CreateContext();
        var form = NewForm(ana.Email);
        form.Id = bob.Id;

        var result = await new UserService(context).UpdateUser(form);

        Assert.False(result.Succeeded);
        await using var check = _database.CreateContext();
        Assert.Equal(bob.Email, (await check.Set<User>().SingleAsync(user => user.Id == bob.Id)).Email);
    }

    [Fact]
    public async Task UpdateUser_ReturnsNotFoundForUnknownId()
    {
        await using var context = _database.CreateContext();
        var form = NewForm("ana@test.ro");
        form.Id = Guid.NewGuid();

        var result = await new UserService(context).UpdateUser(form);

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task GetUsers_OrdersByLastNameThenFirstName()
    {
        await using var context = _database.CreateContext();
        var service = new UserService(context);
        await service.AddUser(NewForm("1@test.ro", "Bob", "Pop"));
        await service.AddUser(NewForm("2@test.ro", "Zoe", "Albu"));
        await service.AddUser(NewForm("3@test.ro", "Ana", "Pop"));

        var users = await service.GetUsers();

        Assert.Equal(["Zoe Albu", "Ana Pop", "Bob Pop"], users.Select(user => user.FullName));
    }

    [Fact]
    public async Task GetUserForm_ReturnsStoredValuesOrNull()
    {
        var ana = await _database.AddUserAsync("Ana");
        await using var context = _database.CreateContext();
        var service = new UserService(context);

        var form = await service.GetUserForm(ana.Id);

        Assert.NotNull(form);
        Assert.Equal((ana.Id, ana.FirstName, ana.LastName, ana.Email),
            (form.Id, form.FirstName, form.LastName, form.Email));
        Assert.Null(await service.GetUserForm(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteUser_RemovesUserWithoutTrips()
    {
        var ana = await _database.AddUserAsync("Ana");
        await using var context = _database.CreateContext();

        var result = await new UserService(context).DeleteUser(ana.Id);

        Assert.True(result.Succeeded);
        await using var check = _database.CreateContext();
        Assert.False(await check.Set<User>().AnyAsync());
    }

    [Fact]
    public async Task DeleteUser_RejectsTripMember()
    {
        var ana = await _database.AddUserAsync("Ana");
        await _database.AddTripAsync(ana);
        await using var context = _database.CreateContext();

        var result = await new UserService(context).DeleteUser(ana.Id);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        await SingleUserAsync();
    }

    [Fact]
    public async Task DeleteUser_ReturnsNotFoundForUnknownId()
    {
        await using var context = _database.CreateContext();

        var result = await new UserService(context).DeleteUser(Guid.NewGuid());

        Assert.True(result.IsNotFound);
    }

    public void Dispose() => _database.Dispose();

    private static UserFormModel NewForm(string email, string firstName = "Ana", string lastName = "Test") =>
        new() { FirstName = firstName, LastName = lastName, Email = email };

    private async Task<User> SingleUserAsync()
    {
        await using var context = _database.CreateContext();
        return await context.Set<User>().SingleAsync();
    }
}
