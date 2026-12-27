using System.Net;
using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;

namespace WebApp.Tests;

public sealed class TripFormTests : IDisposable
{
    private readonly WebAppFactory _factory = new();

    [Fact]
    public async Task CreateTrip_RedirectsToTheDetailsOfTheNewTrip()
    {
        var client = _factory.CreateNonRedirectingClient();
        var fields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await WebAppFactory.GetAntiforgeryToken(client, "/Trip/Create"),
            ["Name"] = "Vacanta",
            ["Destination"] = "Roma",
            ["StartDate"] = "2027-07-01",
            ["EndDate"] = "2027-07-10",
            ["Currency"] = "EUR"
        };

        var response = await client.PostAsync("/Trip/Create", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        await using var context = _factory.Database.CreateContext();
        var id = (await context.Set<Trip>().SingleAsync()).Id;
        Assert.Equal($"/Trip/Details/{id}", response.Headers.Location!.OriginalString);
    }

    public void Dispose() => _factory.Dispose();
}
