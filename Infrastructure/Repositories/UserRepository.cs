using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class UserRepository(ApplicationDbContext database) : IUserRepo
{
    public Task<List<UserFilter>> GetListOfUsersAsync() =>
        database.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Select(user => new UserFilter
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Age = user.Age
            })
            .ToListAsync();

    public Task<UserFilter?> GetUserAsync(int id) =>
        database.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => new UserFilter
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Age = user.Age
            })
            .FirstOrDefaultAsync();
}
