namespace WebApp.Models;

/// <summary>A participant's share of an expense. <c>Percentage</c> is set only for percentage splits.</summary>
public record ShareAllocation(Guid UserId, decimal Amount, decimal? Percentage);
