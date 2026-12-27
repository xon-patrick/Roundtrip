using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;

namespace WebApp.Tests;

public sealed class TripEventFormTests : IDisposable
{
    private readonly WebAppFactory _factory = new() { ServerCulture = CultureInfo.GetCultureInfo("ro-RO") };

    [Fact]
    public async Task CreateEvent_ThroughTheForm()
    {
        var trip = await _factory.Database.AddTripAsync();
        var client = _factory.CreateNonRedirectingClient();

        var form = await GetPage(client, $"/TripEvent/Create?tripId={trip.Id}");
        Assert.Matches(Input("StartsAt", "datetime-local", "2027-07-01T12:00"), form);
        var response = await client.PostAsync("/TripEvent/Create",
            new FormUrlEncodedContent(await FormFields(client, trip)));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/TripEvent?tripId={trip.Id}", response.Headers.Location!.OriginalString);
        await using var context = _factory.Database.CreateContext();
        var entry = await context.Set<TripEvent>().SingleAsync();
        Assert.Equal((trip.Id, "Colosseum", new DateTime(2027, 7, 2, 18, 30, 0), 12.50m),
            (entry.TripId, entry.Title, entry.StartsAt, entry.EstimatedCost));
        var index = await GetPage(client, $"/TripEvent?tripId={trip.Id}");
        Assert.Contains("02.07.2027 18:30", index);
        Assert.Contains("12.50 EUR", index);
        Assert.Contains("nu intră în solduri", index);
        Assert.Contains($"href=\"/TripEvent?tripId={trip.Id}\"", await GetPage(client, $"/Trip/Details/{trip.Id}"));
    }

    [Fact]
    public async Task EditEvent_ThroughTheForm()
    {
        var trip = await _factory.Database.AddTripAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip);
        await client.PostAsync("/TripEvent/Create", new FormUrlEncodedContent(fields));
        await using var context = _factory.Database.CreateContext();
        var id = (await context.Set<TripEvent>().AsNoTracking().SingleAsync()).Id;

        var form = await GetPage(client, $"/TripEvent/Edit/{id}");
        Assert.Contains("Modifică evenimentul", form);
        Assert.Matches(Input("StartsAt", "datetime-local", "2027-07-02T18:30"), form);
        fields["Id"] = id.ToString();
        fields["Title"] = "Forum";
        fields["StartsAt"] = "2027-07-03T09:05";
        fields["EstimatedCost"] = "";
        var response = await client.PostAsync($"/TripEvent/Edit/{id}", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/TripEvent?tripId={trip.Id}", response.Headers.Location!.OriginalString);
        var entry = await context.Set<TripEvent>().AsNoTracking().SingleAsync();
        Assert.Equal(("Forum", new DateTime(2027, 7, 3, 9, 5, 0), (decimal?)null),
            (entry.Title, entry.StartsAt, entry.EstimatedCost));
    }

    [Theory]
    [InlineData("2027-07-11T00:00", "12.50", "trebuie să fie în intervalul excursiei")]
    [InlineData("2027-07-02T18:30", "10.001", "cel mult 2 zecimale")]
    [InlineData("2027-07-02T18:30", "-1", "Costul estimat trebuie să fie între 0 și 9999999999.99.")]
    [InlineData("2027-07-02T18:30", "abc", "Valoarea „abc” nu este validă pentru câmpul Cost estimat.")]
    [InlineData("", "12.50", "Data și ora sunt obligatorii.")]
    public async Task InvalidEvent_ShowsAMessageAndKeepsTheEnteredData(string startsAt, string cost, string message)
    {
        var trip = await _factory.Database.AddTripAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip);
        fields["StartsAt"] = startsAt;
        fields["EstimatedCost"] = cost;

        var response = await client.PostAsync("/TripEvent/Create", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains(message, page);
        Assert.Contains("value=\"Colosseum\"", page);
        Assert.Matches(Input("StartsAt", "datetime-local", startsAt), page);
        Assert.Contains($"value=\"{cost}\"", page);
        await using var context = _factory.Database.CreateContext();
        Assert.False(await context.Set<TripEvent>().AnyAsync());
    }

    [Fact]
    public async Task DeleteAndUnknownIds()
    {
        var trip = await _factory.Database.AddTripAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip);
        await client.PostAsync("/TripEvent/Create", new FormUrlEncodedContent(fields));
        await using var context = _factory.Database.CreateContext();
        var id = (await context.Set<TripEvent>().AsNoTracking().SingleAsync()).Id;

        string[] urls =
        [
            $"/TripEvent?tripId={Guid.NewGuid()}",
            $"/TripEvent/Create?tripId={Guid.NewGuid()}",
            $"/TripEvent/Edit/{Guid.NewGuid()}"
        ];
        foreach (var url in urls)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        }

        var deleted = await client.PostAsync($"/TripEvent/Delete/{id}?tripId={trip.Id}",
            new FormUrlEncodedContent(fields));
        Assert.Equal($"/TripEvent?tripId={trip.Id}", deleted.Headers.Location!.OriginalString);
        Assert.False(await context.Set<TripEvent>().AnyAsync());

        // Both a complete and an invalid form.
        foreach (var cost in new[] { "12.50", "abc" })
        {
            fields["EstimatedCost"] = cost;
            fields["TripId"] = Guid.NewGuid().ToString();
            var create = await client.PostAsync("/TripEvent/Create", new FormUrlEncodedContent(fields));
            var edit = await client.PostAsync($"/TripEvent/Edit/{Guid.NewGuid()}", new FormUrlEncodedContent(fields));

            Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        }
    }

    public void Dispose() => _factory.Dispose();

    private static string Input(string name, string type, string value) =>
        $"<input(?=[^>]*type=\"{type}\")(?=[^>]*value=\"{value}\")[^>]*name=\"{name}\"";

    private static async Task<Dictionary<string, string>> FormFields(HttpClient client, Trip trip) => new()
    {
        ["__RequestVerificationToken"] =
            await WebAppFactory.GetAntiforgeryToken(client, $"/TripEvent/Create?tripId={trip.Id}"),
        ["TripId"] = trip.Id.ToString(),
        ["Title"] = "Colosseum",
        ["Location"] = "Piazza del Colosseo",
        ["StartsAt"] = "2027-07-02T18:30",
        ["EstimatedCost"] = "12.50"
    };

    private static async Task<string> GetPage(HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));
}
