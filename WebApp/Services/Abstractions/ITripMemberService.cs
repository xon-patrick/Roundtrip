using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface ITripMemberService
{
    /// <summary>The members of the trip, in the order of <see cref="IUserService.GetUsers"/>.</summary>
    Task<List<UserRecord>> GetMembers(Guid tripId);

    /// <summary>The users who can still be added to the trip, in the same order.</summary>
    Task<List<UserRecord>> GetAvailableUsers(Guid tripId);

    Task<OperationResult> AddMember(Guid tripId, Guid userId);

    /// <summary>Fails for a member who appears in an expense or a settlement of the trip.</summary>
    Task<OperationResult> RemoveMember(Guid tripId, Guid userId);
}
