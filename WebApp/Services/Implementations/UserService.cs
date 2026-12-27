using Microsoft.EntityFrameworkCore;
using WebApp.Database;
using WebApp.Database.Entities;
using WebApp.Models;
using WebApp.Services.Abstractions;

namespace WebApp.Services.Implementations;

public class UserService(WebAppDatabaseContext context) : IUserService
{
    private const string DuplicateEmailError = "Există deja un utilizator cu acest email.";
    private const string TripMemberError = "Un utilizator care participă la o excursie nu poate fi șters.";

    public async Task<List<UserRecord>> GetUsers()
    {
        return await context.Set<User>()
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ThenBy(user => user.Id)
            .Select(user => new UserRecord
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email
            })
            .ToListAsync();
    }

    public async Task<UserFormModel?> GetUserForm(Guid id)
    {
        return await context.Set<User>()
            .Where(user => user.Id == id)
            .Select(user => new UserFormModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email
            })
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult> AddUser(UserFormModel user)
    {
        var email = NormalizeEmail(user.Email);
        if (await IsEmailTaken(email, Guid.Empty))
        {
            return OperationResult.Fail(DuplicateEmailError);
        }

        var entry = new User
        {
            FirstName = user.FirstName.Trim(),
            LastName = user.LastName.Trim(),
            Email = email
        };

        context.Add(entry);
        return await Save(entry);
    }

    public async Task<OperationResult> UpdateUser(UserFormModel user)
    {
        var entry = await context.Set<User>().FirstOrDefaultAsync(e => e.Id == user.Id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        var email = NormalizeEmail(user.Email);
        if (await IsEmailTaken(email, entry.Id))
        {
            return OperationResult.Fail(DuplicateEmailError);
        }

        entry.FirstName = user.FirstName.Trim();
        entry.LastName = user.LastName.Trim();
        entry.Email = email;
        return await Save(entry);
    }

    public async Task<OperationResult> DeleteUser(Guid id)
    {
        var entry = await context.Set<User>().FirstOrDefaultAsync(user => user.Id == id);
        if (entry == null)
        {
            return OperationResult.NotFound();
        }

        // Membership is the only reference checked. That is enough only because TripMemberService.RemoveMember keeps as
        // a member anyone who paid an expense, holds a share or is on either side of a settlement in that trip.
        if (await context.Set<TripMember>().AnyAsync(member => member.UserId == id))
        {
            return OperationResult.Fail(TripMemberError);
        }

        context.Remove(entry);
        await context.SaveChangesAsync();
        return OperationResult.Success();
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private Task<bool> IsEmailTaken(string email, Guid ownId) =>
        context.Set<User>().AnyAsync(user => user.Email == email && user.Id != ownId);

    private async Task<OperationResult> Save(User entry)
    {
        try
        {
            await context.SaveChangesAsync();
            return OperationResult.Success();
        }
        catch (DbUpdateException)
        {
            // Another request can take the email between the check and the save, and then the unique index fails.
            if (!await IsEmailTaken(entry.Email, entry.Id))
            {
                throw;
            }

            return OperationResult.Fail(DuplicateEmailError);
        }
    }
}
