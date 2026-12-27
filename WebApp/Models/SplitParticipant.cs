namespace WebApp.Models;

/// <summary>A participant in a split. <c>Value</c> is an amount or a percentage, depending on the split type.</summary>
public record SplitParticipant(Guid UserId, decimal? Value);
