using WebApp.Models;

namespace WebApp.Services.Abstractions;

public interface IUserService
{
    /// <summary>All users, ordered by last name, first name and id.</summary>
    Task<List<UserRecord>> GetUsers();

    Task<UserFormModel?> GetUserForm(Guid id);

    Task<OperationResult> AddUser(UserFormModel user);

    Task<OperationResult> UpdateUser(UserFormModel user);

    Task<OperationResult> DeleteUser(Guid id);
}
