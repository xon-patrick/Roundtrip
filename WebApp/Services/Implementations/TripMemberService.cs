using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class TripMemberService(WebAppDatabaseContext context, IUserService userService) : ITripMemberService
{
    private const string DuplicateMemberError = "Utilizatorul participă deja la această excursie.";
    private const string MemberInUseError =
        "Participantul apare în cheltuieli sau plăți și nu poate fi scos din excursie.";

    public async Task<List<UserRecord>> GetMembers(Guid tripId) => await GetUsersByMembership(tripId, true);

    public async Task<List<UserRecord>> GetAvailableUsers(Guid tripId) => await GetUsersByMembership(tripId, false);

    public async Task<OperationResult> AddMember(Guid tripId, Guid userId)
    {
        if (!await context.Set<Trip>().AnyAsync(trip => trip.Id == tripId)
            || !await context.Set<User>().AnyAsync(user => user.Id == userId))
        {
            return OperationResult.NotFound();
        }

        if (await IsMember(tripId, userId))
        {
            return OperationResult.Fail(DuplicateMemberError);
        }

        context.Add(new TripMember { TripId = tripId, UserId = userId });
        try
        {
            await context.SaveChangesAsync();
            return OperationResult.Success();
        }
        catch (DbUpdateException)
        {
            // Another request can add the same member between the check and the save, and then the key fails.
            if (!await IsMember(tripId, userId))
            {
                throw;
            }

            return OperationResult.Fail(DuplicateMemberError);
        }
    }

    public async Task<OperationResult> RemoveMember(Guid tripId, Guid userId)
    {
        var entry = await context.Set<TripMember>()
            .FirstOrDefaultAsync(member => member.TripId == tripId && member.UserId == userId);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        // UserService.DeleteUser relies on this: whoever appears in a trip's money stays a member of it.
        if (await IsInUse(tripId, userId))
        {
            return OperationResult.Fail(MemberInUseError);
        }

        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    private async Task<List<UserRecord>> GetUsersByMembership(Guid tripId, bool members)
    {
        var memberIds = await context.Set<TripMember>()
            .Where(member => member.TripId == tripId)
            .Select(member => member.UserId)
            .ToHashSetAsync();

        var users = await userService.GetUsers();
        return users.Where(user => memberIds.Contains(user.Id) == members).ToList();
    }

    private Task<bool> IsMember(Guid tripId, Guid userId) =>
        context.Set<TripMember>().AnyAsync(member => member.TripId == tripId && member.UserId == userId);

    private async Task<bool> IsInUse(Guid tripId, Guid userId) =>
        await context.Set<Expense>()
            .AnyAsync(expense => expense.TripId == tripId && expense.PaidByUserId == userId)
        || await context.Set<ExpenseShare>()
            .AnyAsync(share => share.Expense.TripId == tripId && share.UserId == userId)
        || await context.Set<Settlement>()
            .AnyAsync(settlement => settlement.TripId == tripId
                                    && (settlement.FromUserId == userId || settlement.ToUserId == userId));
}
