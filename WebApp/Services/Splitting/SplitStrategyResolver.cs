using WebApp.Database.Entities;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Splitting;

/// <summary>Picks among the registered strategies, so a new split type needs no change here.</summary>
public class SplitStrategyResolver(IEnumerable<ISplitStrategy> strategies) : ISplitStrategyResolver
{
    private readonly Dictionary<SplitType, ISplitStrategy> _strategies = strategies.ToDictionary(s => s.Type);

    public ISplitStrategy Resolve(SplitType type) =>
        _strategies.TryGetValue(type, out var strategy)
            ? strategy
            : throw new InvalidOperationException($"No split strategy is registered for '{type}'.");
}
