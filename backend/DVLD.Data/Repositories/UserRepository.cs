using DVLD.Data.Entities;
using DVLD.Data.Context;
using Microsoft.EntityFrameworkCore;
namespace DVLD.Data.Repositories;


public class UserRepository : IUserRepository
{
    private readonly DvldDbContext _context;

    public UserRepository(DvldDbContext context)
    {
        _context = context;
    }

    public async Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Users.AsNoTracking()
            .OrderBy(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Users.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<bool> UserNameExistsAsync(
        string userName,
        int? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users.AsQueryable();

        if (excludedUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludedUserId.Value);
        }

        return await query.AnyAsync(u => u.UserName == userName, cancellationToken);
    }

    public void Add(User user)
    {
        _context.Users.Add(user);
    }

    public void Remove(User user)
    {
        _context.Users.Remove(user);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    
}