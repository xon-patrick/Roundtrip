using WebApp.Database.Entities;

namespace WebApp.Services.Abstractions;

public interface ISplitStrategyResolver
{
    /// <summary>Throws <see cref="InvalidOperationException"/> if no strategy is registered for the type.</summary>
    ISplitStrategy Resolve(SplitType type);
}
