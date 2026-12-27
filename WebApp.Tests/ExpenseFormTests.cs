using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using WebApp.Database.Entities;

namespace WebApp.Tests;

public sealed class ExpenseFormTests : IDisposable
{
    private readonly WebAppFactory _factory = new() { ServerCulture = CultureInfo.GetCultureInfo("ro-RO") };

    [Fact]
    public async Task PostExpense_ParsesDecimalPointUnderRomanianCulture()
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);

        var response = await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Expense?tripId={trip.Id}", response.Headers.Location!.OriginalString);
        await using var context = _factory.Database.CreateContext();
        Assert.Equal(12.50m, (await context.Set<Expense>().SingleAsync()).Amount);
    }

    [Fact]
    public async Task ExpensePages_RenderTheStoredExpense()
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);
        fields["SplitType"] = "Percentage";
        fields["Participants[0].Value"] = "100";
        await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));
        await using var context = _factory.Database.CreateContext();
        var expense = await context.Set<Expense>().SingleAsync();

        var index = await GetPage(client, $"/Expense?tripId={trip.Id}");
        var edit = await GetPage(client, $"/Expense/Edit/{expense.Id}");
        var details = await GetPage(client, $"/Trip/Details/{trip.Id}");

        Assert.Contains("12.50 EUR", index);
        Assert.Contains("Ana Test", index);
        Assert.Contains("Procente", index);
        Assert.Contains("value=\"12.5", edit);
        Assert.Contains("value=\"100", edit);
        Assert.Contains($"href=\"/Expense?tripId={trip.Id}\"", details);
    }

    [Fact]
    public async Task CreateForm_UsesNumberInputsWithStep()
    {
        var (trip, _) = await SeedAsync();

        var page = await GetPage(_factory.CreateClient(), $"/Expense/Create?tripId={trip.Id}");

        Assert.Matches("<input(?=[^>]*type=\"number\")(?=[^>]*step=\"0.01\")[^>]*name=\"Amount\"", page);
        Assert.Matches("<input(?=[^>]*type=\"number\")(?=[^>]*step=\"0.01\")[^>]*name=\"Participants\\[0\\].Value\"", page);
        Assert.Contains("Sume exacte", page);
        Assert.Contains("expense-form", page);
    }

    [Theory]
    [InlineData("12.50", "60", "Procentele introduse trebuie să dea exact 100.")]
    [InlineData("10.001", "100", "cel mult 2 zecimale")]
    [InlineData("abc", "100", "Valoarea „abc” nu este validă pentru câmpul Suma.")]
    [InlineData("12.50", "xyz", "Valoarea „xyz” nu este validă pentru câmpul Valoare.")]
    [InlineData("0", "100", "Suma trebuie să fie între 0.01 și 9999999999.99.")]
    public async Task InvalidExpense_ShowsAMessageAndKeepsTheEnteredData(string amount, string value, string message)
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);
        fields["Description"] = "Bilete avion";
        fields["Amount"] = amount;
        fields["SplitType"] = "Percentage";
        fields["Participants[0].Value"] = value;

        var response = await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains(message, page);
        Assert.Contains("value=\"Bilete avion\"", page);
        Assert.Contains($"value=\"{amount}\"", page);
        Assert.Contains($"value=\"{value}\"", page);
        Assert.Contains("Ana Test", page);
        await using var context = _factory.Database.CreateContext();
        Assert.False(await context.Set<Expense>().AnyAsync());
    }

    [Fact]
    public async Task InvalidDate_HasARomanianMessage()
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);
        fields["Date"] = "ieri";

        var response = await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));

        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Valoarea „ieri” nu este validă pentru câmpul Data.", page);
    }

    [Fact]
    public async Task CreateForm_OfATripWithoutMembersAsksForThem()
    {
        var trip = await _factory.Database.AddTripAsync();

        var page = await GetPage(_factory.CreateClient(), $"/Expense/Create?tripId={trip.Id}");

        Assert.Contains("Adăugați mai întâi participanți", page);
        Assert.DoesNotContain("name=\"Amount\"", page);
    }

    [Fact]
    public async Task DeleteExpense_ReturnsToTheExpensesOfTheTrip()
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);
        await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));
        await using var context = _factory.Database.CreateContext();
        var expense = await context.Set<Expense>().SingleAsync();
        var token = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = fields["__RequestVerificationToken"]
        };

        var response = await client.PostAsync($"/Expense/Delete/{expense.Id}?tripId={trip.Id}",
            new FormUrlEncodedContent(token));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Expense?tripId={trip.Id}", response.Headers.Location!.OriginalString);
        Assert.False(await context.Set<Expense>().AnyAsync());
    }

    [Fact]
    public async Task UnknownTripOrExpense_Returns404()
    {
        var (trip, ana) = await SeedAsync();
        var client = _factory.CreateNonRedirectingClient();
        var fields = await FormFields(client, trip, ana);

        string[] urls =
        [
            $"/Expense?tripId={Guid.NewGuid()}",
            $"/Expense/Create?tripId={Guid.NewGuid()}",
            $"/Expense/Edit/{Guid.NewGuid()}"
        ];
        foreach (var url in urls)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        }

        // Both a complete and an invalid form.
        foreach (var amount in new[] { "12.50", "abc" })
        {
            fields["Amount"] = amount;
            fields["TripId"] = Guid.NewGuid().ToString();
            var create = await client.PostAsync("/Expense/Create", new FormUrlEncodedContent(fields));
            var edit = await client.PostAsync($"/Expense/Edit/{Guid.NewGuid()}", new FormUrlEncodedContent(fields));

            Assert.Equal(HttpStatusCode.NotFound, create.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        }
    }

    public void Dispose() => _factory.Dispose();

    private async Task<(Trip Trip, User Member)> SeedAsync()
    {
        var ana = await _factory.Database.AddUserAsync("Ana");
        return (await _factory.Database.AddTripAsync(ana), ana);
    }

    private static async Task<Dictionary<string, string>> FormFields(HttpClient client, Trip trip, User member) => new()
    {
        ["__RequestVerificationToken"] =
            await WebAppFactory.GetAntiforgeryToken(client, $"/Expense/Create?tripId={trip.Id}"),
        ["TripId"] = trip.Id.ToString(),
        ["PaidByUserId"] = member.Id.ToString(),
        ["Description"] = "Cina",
        ["Amount"] = "12.50",
        ["Date"] = "2027-07-02",
        ["SplitType"] = "Equal",
        ["Participants[0].UserId"] = member.Id.ToString(),
        ["Participants[0].Selected"] = "true"
    };

    private static async Task<string> GetPage(HttpClient client, string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));
}
