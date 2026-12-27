using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Services.Abstractions;
using WebApp.Services.Implementations;
using WebApp.Services.Splitting;

namespace WebApp;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddDbContext<WebAppDatabaseContext>(e => 
            e.UseNpgsql(builder.Configuration.GetConnectionString("WebAppDatabase"),
                o => o.EnableRetryOnFailure(3)));
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ITripService, TripService>();
        builder.Services.AddScoped<ITripMemberService, TripMemberService>();
        builder.Services.AddScoped<ISplitStrategy, EqualSplitStrategy>();
        builder.Services.AddScoped<ISplitStrategy, ExactSplitStrategy>();
        builder.Services.AddScoped<ISplitStrategy, PercentageSplitStrategy>();
        builder.Services.AddScoped<ISplitStrategyResolver, SplitStrategyResolver>();
        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        // Forms always use the invariant culture (12.50, not 12,50), whatever the server's Windows settings are.
        app.UseRequestLocalization(options =>
        {
            options.SetDefaultCulture(CultureInfo.InvariantCulture.Name);
            options.SupportedCultures = [CultureInfo.InvariantCulture];
            options.SupportedUICultures = [CultureInfo.InvariantCulture];
            options.RequestCultureProviders.Clear();
        });
        app.UseRouting();

        app.UseAuthorization();

        app.MapStaticAssets();
        app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();

        if (app.Configuration.GetValue("ApplyMigrations", true))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<WebAppDatabaseContext>().Database.MigrateAsync();
        }

        await app.RunAsync();
    }
}