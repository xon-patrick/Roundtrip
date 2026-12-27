using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebApp.Database;

namespace WebApp.Tests;

/// <summary>The whole application, running on the SQLite database of <see cref="Database"/>.</summary>
public sealed class WebAppFactory : WebApplicationFactory<Program>
{
    public TestDatabase Database { get; } = new();

    /// <summary>The culture a request has before the application's own middleware runs, as set by the server.</summary>
    public CultureInfo? ServerCulture { get; init; }

    public HttpClient CreateNonRedirectingClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Reads the antiforgery token of a form page; the client keeps the matching cookie.</summary>
    public static async Task<string> GetAntiforgeryToken(HttpClient client, string formUrl)
    {
        var page = await client.GetStringAsync(formUrl);
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"No antiforgery token on {formUrl}.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ApplyMigrations", "false");
        builder.ConfigureTestServices(services =>
        {
            // Both registrations carry the Npgsql options, and EF refuses two providers.
            services.RemoveAll<DbContextOptions<WebAppDatabaseContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<WebAppDatabaseContext>>();
            services.AddDbContext<WebAppDatabaseContext>(options => options.UseSqlite(Database.Connection));
            if (ServerCulture != null)
            {
                services.AddSingleton<IStartupFilter>(new CultureStartupFilter(ServerCulture));
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            Database.Dispose();
        }
    }

    private sealed class CultureStartupFilter(CultureInfo culture) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
