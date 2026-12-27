using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;
using WebApp.Services.Splitting;

namespace WebApp.Tests;

public class SplitStrategyTests
{
    private const decimal ColumnLimit = 9999999999.99m;

    [Theory]
    [InlineData("100", "33.34 33.33 33.33")]
    [InlineData("0.01", "0.01 0 0")]
    [InlineData("0.02", "0.01 0.01 0")]
    [InlineData("9999999999.99", "3333333333.33 3333333333.33 3333333333.33")]
    public void Equal_GivesTheLeftoverCentsInTheOrderReceived(string total, string expected)
    {
        var shares = Split(SplitType.Equal, Decimals(total)[0], null, null, null);

        Assert.Equal(Decimals(expected), shares.Select(share => share.Amount));
        Assert.All(shares, share => Assert.Null(share.Percentage));
    }

    [Fact]
    public void Equal_IgnoresTheValues()
    {
        var shares = Split(SplitType.Equal, 10m, -5m, 0m, decimal.MaxValue, 1.234m);

        Assert.Equal([2.5m, 2.5m, 2.5m, 2.5m], shares.Select(share => share.Amount));
    }

    [Fact]
    public void Exact_KeepsTheGivenAmounts()
    {
        var shares = Split(SplitType.Exact, 50m, 20m, 30m);

        Assert.Equal([20m, 30m], shares.Select(share => share.Amount));
        Assert.All(shares, share => Assert.Null(share.Percentage));
    }

    [Theory]
    [InlineData("0.05", "50 50", "0.03 0.02")]
    [InlineData("100", "33.33 33.33 33.34", "33.33 33.33 33.34")]
    [InlineData("0.01", "33.33 33.33 33.34", "0.01 0 0")]
    [InlineData("9999999999.99", "100", "9999999999.99")]
    public void Percentage_RoundsDownAndGivesTheLeftoverCentsInOrder(string total, string percentages, string expected)
    {
        var values = Decimals(percentages).Cast<decimal?>().ToArray();

        var shares = Split(SplitType.Percentage, Decimals(total)[0], values);

        Assert.Equal(Decimals(expected), shares.Select(share => share.Amount));
        Assert.Equal(values, shares.Select(share => share.Percentage));
    }

    [Theory]
    [InlineData(SplitType.Equal)]
    [InlineData(SplitType.Exact)]
    [InlineData(SplitType.Percentage)]
    public void AnyStrategy_KeepsTheOrderAndAddsUpToTheTotal(SplitType type)
    {
        SplitParticipant[] participants = [new(Guid.NewGuid(), 25m), new(Guid.NewGuid(), 75m)];

        var result = Strategy(type).Split(100m, participants);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(participants.Select(p => p.UserId), result.Value!.Select(share => share.UserId));
        Assert.Equal(100m, result.Value!.Sum(share => share.Amount));
    }

    [Theory]
    [InlineData(SplitType.Equal)]
    [InlineData(SplitType.Exact)]
    [InlineData(SplitType.Percentage)]
    public void AnyStrategy_RejectsAnEmptyList(SplitType type) =>
        AssertFails(Strategy(type).Split(100m, []));

    [Theory]
    [InlineData(SplitType.Equal)]
    [InlineData(SplitType.Exact)]
    [InlineData(SplitType.Percentage)]
    public void AnyStrategy_RejectsADuplicateParticipant(SplitType type)
    {
        var id = Guid.NewGuid();

        AssertFails(Strategy(type).Split(100m, [new(id, 50m), new(id, 50m)]));
    }

    [Theory]
    [InlineData(SplitType.Equal, "0")]
    [InlineData(SplitType.Equal, "-100")]
    [InlineData(SplitType.Equal, "100.001")]
    [InlineData(SplitType.Exact, "0")]
    [InlineData(SplitType.Exact, "-100")]
    [InlineData(SplitType.Exact, "100.001")]
    [InlineData(SplitType.Percentage, "0")]
    [InlineData(SplitType.Percentage, "-100")]
    [InlineData(SplitType.Percentage, "100.001")]
    public void AnyStrategy_RejectsAnInvalidTotal(SplitType type, string total) =>
        AssertFails(Strategy(type).Split(Decimals(total)[0], [new(Guid.NewGuid(), 100m)]));

    [Theory]
    [InlineData(SplitType.Equal, null, null)]
    [InlineData(SplitType.Exact, "79228162514264337593543950335", "79228162514264337593543950335")]
    [InlineData(SplitType.Percentage, "50", "50")]
    public void AnyStrategy_RejectsAHugeTotalWithoutThrowing(SplitType type, string? first, string? second)
    {
        SplitParticipant[] participants =
        [
            new(Guid.NewGuid(), first == null ? null : Decimals(first)[0]),
            new(Guid.NewGuid(), second == null ? null : Decimals(second)[0])
        ];

        AssertFails(Strategy(type).Split(decimal.MaxValue, participants));
    }

    [Theory]
    [InlineData(SplitType.Equal, "1 1")]
    [InlineData(SplitType.Exact, "9999999999.98 0.01")]
    [InlineData(SplitType.Percentage, "50 50")]
    public void AnyStrategy_AcceptsTheColumnLimitAndRejectsMore(SplitType type, string values)
    {
        var participants = Decimals(values).Select(v => new SplitParticipant(Guid.NewGuid(), v)).ToList();

        var accepted = Strategy(type).Split(ColumnLimit, participants);

        Assert.True(accepted.Succeeded, accepted.Error);
        Assert.Equal(ColumnLimit, accepted.Value!.Sum(share => share.Amount));
        // A single participant with a matching value, so only the limit can reject the larger total.
        var above = ColumnLimit + 0.01m;
        AssertFails(Strategy(type).Split(above, [new(Guid.NewGuid(), type == SplitType.Percentage ? 100m : above)]));
    }

    [Theory]
    [InlineData(SplitType.Exact, null)]
    [InlineData(SplitType.Exact, "0")]
    [InlineData(SplitType.Exact, "-10")]
    [InlineData(SplitType.Exact, "10.001")]
    [InlineData(SplitType.Percentage, null)]
    [InlineData(SplitType.Percentage, "0")]
    [InlineData(SplitType.Percentage, "-10")]
    [InlineData(SplitType.Percentage, "10.001")]
    public void ValueStrategies_RejectAnInvalidValue(SplitType type, string? invalid)
    {
        decimal? value = invalid == null ? null : Decimals(invalid)[0];
        // The other two values complete the sum without exceeding 100 each (for -10 they are 60 and 50),
        // so only the per-value check can reject the list.
        var rest = 40m - (value ?? 0m);

        AssertFails(Strategy(type).Split(
            100m, [new(Guid.NewGuid(), value), new(Guid.NewGuid(), 60m), new(Guid.NewGuid(), rest)]));
    }

    [Theory]
    [InlineData(SplitType.Exact, "20 29.99")]
    [InlineData(SplitType.Exact, "20 30.01")]
    [InlineData(SplitType.Percentage, "50 49")]
    [InlineData(SplitType.Percentage, "50 51")]
    public void ValueStrategies_RejectAWrongSum(SplitType type, string values)
    {
        var participants = Decimals(values).Select(v => new SplitParticipant(Guid.NewGuid(), v)).ToList();

        AssertFails(Strategy(type).Split(50m, participants));
    }

    [Theory]
    [InlineData(SplitType.Exact)]
    [InlineData(SplitType.Percentage)]
    public void ValueStrategies_RejectHugeValuesWithoutThrowing(SplitType type) =>
        AssertFails(Strategy(type).Split(
            ColumnLimit, [new(Guid.NewGuid(), decimal.MaxValue), new(Guid.NewGuid(), decimal.MaxValue)]));

    [Theory]
    [InlineData(SplitType.Equal, null)]
    [InlineData(SplitType.Exact, "12.50")]
    [InlineData(SplitType.Percentage, "40")]
    public void GetEnteredValue_GivesBackWhatTheParticipantTyped(SplitType type, string? expected)
    {
        var share = new ShareAllocation(Guid.NewGuid(), 12.50m, 40m);

        var value = Strategy(type).GetEnteredValue(share);

        Assert.Equal(expected == null ? (decimal?)null : Decimals(expected)[0], value);
    }

    [Fact]
    public void Resolver_ReturnsTheRegisteredStrategyForEveryType()
    {
        using var application = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("ApplyMigrations", "false"));
        using var scope = application.Services.CreateScope();
        var resolver = scope.ServiceProvider.GetRequiredService<ISplitStrategyResolver>();

        Assert.All(Enum.GetValues<SplitType>(), type => Assert.Equal(type, resolver.Resolve(type).Type));
    }

    [Fact]
    public void Resolver_ThrowsForAnUnregisteredType()
    {
        var resolver = new SplitStrategyResolver([new EqualSplitStrategy()]);

        var exception = Assert.Throws<InvalidOperationException>(() => resolver.Resolve(SplitType.Exact));

        Assert.Contains(nameof(SplitType.Exact), exception.Message);
    }

    private static ISplitStrategy Strategy(SplitType type) => type switch
    {
        SplitType.Equal => new EqualSplitStrategy(),
        SplitType.Exact => new ExactSplitStrategy(),
        SplitType.Percentage => new PercentageSplitStrategy(),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static IReadOnlyList<ShareAllocation> Split(SplitType type, decimal total, params decimal?[] values)
    {
        var participants = values.Select(value => new SplitParticipant(Guid.NewGuid(), value)).ToList();

        var result = Strategy(type).Split(total, participants);

        Assert.True(result.Succeeded, result.Error);
        return result.Value!;
    }

    private static void AssertFails(OperationResult<IReadOnlyList<ShareAllocation>> result)
    {
        Assert.False(result.Succeeded);
        Assert.False(result.IsNotFound);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    // Attributes cannot hold decimals, so the cases are written as space-separated text.
    private static decimal[] Decimals(string text) =>
        text.Split(' ').Select(part => decimal.Parse(part, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
}
