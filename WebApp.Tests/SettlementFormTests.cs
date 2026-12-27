using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;

namespace WebApp.Tests;

public sealed class SettlementFormTests : IDisposable
{
    private readonly WebAppFactory _factory = new() { ServerCulture = CultureInfo.GetCultureInfo("ro-RO") };

    [Fact]
    public async Task ProposedDebt_IsSettledOnceThroughThePageAndCanBeUndone()
    {
        var (trip, ana, bob) = await SeedDebtAsync();
        var client = _factory.CreateNonRedirectingClient();
        var url = $"/Balance?tripId={trip.Id}";

        var page = await GetPage(client, url);
        Assert.Contains("are de primit", page);
        Assert.Contains("datorează", page);
        Assert.Contains("data-disable-on-submit", page);
        var fields = PaymentForm(page);
        Assert.Equal("12.50", fields["Amount"]);
        Assert.Equal(bob.Id.ToString(), fields["FromUserId"]);
        Assert.Equal(ana.Id.ToString(), fields["ToUserId"]);

        var first = await client.PostAsync("/Balance/Add", new FormUrlEncodedContent(fields));
        var second = await client.PostAsync("/Balance/Add", new FormUrlEncodedContent(fields));

        Assert.Equal(url, first.Headers.Location!.OriginalString);
        Assert.Equal(url, second.Headers.Location!.OriginalString);
        await using var context = _factory.Database.CreateContext();
        var settlement = await context.Set<Settlement>().SingleAsync();
        Assert.Equal(12.50m, settlement.Amount);
        page = await GetPage(client, url);
        Assert.Contains("deja achitată", page);
        Assert.Contains("Toate datoriile sunt achitate", page);
        Assert.Contains("Anulează", page);
        Assert.Contains("data-confirm=", page);

        var token = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = fields["__RequestVerificationToken"]
        };
        var undo = await client.PostAsync($"/Balance/Delete/{settlement.Id}?tripId={trip.Id}",
            new FormUrlEncodedContent(token));

        Assert.Equal(url, undo.Headers.Location!.OriginalString);
        Assert.False(await context.Set<Settlement>().AnyAsync());
        Assert.Equal("12.50", PaymentForm(await GetPage(client, url))["Amount"]);
    }

    [Fact]
    public async Task UnknownTripOrSettlement_Returns404()
    {
        var (trip, _, _) = await SeedDebtAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = PaymentForm(await GetPage(client, $"/Balance?tripId={trip.Id}"));
        fields["TripId"] = Guid.NewGuid().ToString();

        var index = await client.GetAsync($"/Balance?tripId={Guid.NewGuid()}");
        var add = await client.PostAsync("/Balance/Add", new FormUrlEncodedContent(fields));
        var delete = await client.PostAsync($"/Balance/Delete/{Guid.NewGuid()}?tripId={trip.Id}",
            new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.NotFound, index.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task TripDetails_LinksToTheBalances()
    {
        var (trip, _, _) = await SeedDebtAsync();

        var page = await GetPage(_factory.CreateClient(), $"/Trip/Details/{trip.Id}");

        Assert.Contains($"href=\"/Balance?tripId={trip.Id}\"", page);
    }

    public void Dispose() => _factory.Dispose();

    // Ana paid 25 for herself and Bob, so Bob owes her 12.50.
    private async Task<(Trip Trip, User Ana, User Bob)> SeedDebtAsync()
    {
        var ana = await _factory.Database.AddUserAsync("Ana");
        var bob = await _factory.Database.AddUserAsync("Bob");
        var trip = await _factory.Database.AddTripAsync(ana, bob);

        await using var context = _factory.Database.CreateContext();
        context.Add(new Expense
        {
            TripId = trip.Id,
            PaidByUserId = ana.Id,
            Description = "Cina",
            Amount = 25m,
            Date = trip.StartDate,
            SplitType = SplitType.Equal,
            Shares = [new ExpenseShare { UserId = ana.Id, Amount = 12.50m }, new ExpenseShare { UserId = bob.Id, Amount = 12.50m }]
        });
        await context.SaveChangesAsync();
        return (trip, ana, bob);
    }

    // The fields of the first "Achitat" form, as the browser would send them.
    private static Dictionary<string, string> PaymentForm(string page)
    {
        var form = Regex.Match(page, "<form[^>]*action=\"/Balance/Add\"[^>]*>.*?</form>", RegexOptions.Singleline);
        Assert.True(form.Success, "No payment form on the page.");
        return Regex.Matches(form.Value, "<input[^>]*>")
            .Select(input => input.Value)
            .ToDictionary(
                input => Regex.Match(input, "name=\"([^\"]*)\"").Groups[1].Value,
                input => Regex.Match(input, "value=\"([^\"]*)\"").Groups[1].Value);
    }

    private static async Task<string> GetPage(HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));
}
