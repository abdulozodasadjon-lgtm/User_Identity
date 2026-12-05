using Domain.Entities;
using Domain.Filters;

namespace Domain.Interfaces;

public interface IUserRepo
{
    Task<List<UserFilter>> GetListOfUsersAsync();
    Task<UserFilter?> GetUserAsync(int id);
} 