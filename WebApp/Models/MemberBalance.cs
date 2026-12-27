namespace WebApp.Models;

/// <summary>A positive amount is owed to the member, a negative one is owed by the member.</summary>
public record MemberBalance(Guid UserId, string Name, decimal Amount);
