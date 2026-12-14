using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DvldDbContext _context;

    public UserRepository(DvldDbContext context)
    {
        _context = context;
    }

    public Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.Users
            .AsNoTracking()
            .Include(u => u.Person)
            .OrderBy(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Keep the entity tracked so updates can be saved, and load response details.
        return _context.Users
            .Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        return _context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);
    }

    public Task<bool> UserNameExistsAsync(
        string userName,
        int? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        return _context.Users.AnyAsync(
            u => u.UserName == userName &&
                 (!excludedUserId.HasValue || u.Id != excludedUserId.Value),
            cancellationToken);
    }

    public Task<bool> PersonHasUserAsync(
        int personId,
        int? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        return _context.Users.AnyAsync(
            u => u.PersonId == personId &&
                 (!excludedUserId.HasValue || u.Id != excludedUserId.Value),
            cancellationToken);
    }

    public void Add(User user) => _context.Users.Add(user);

    public void Remove(User user) => _context.Users.Remove(user);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
