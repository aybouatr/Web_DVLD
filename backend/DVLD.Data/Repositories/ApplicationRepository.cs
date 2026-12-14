using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private readonly DvldDbContext _context;

    public ApplicationRepository(DvldDbContext context)
    {
        _context = context;
    }

    public Task<List<Application>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .AsNoTracking()
            .Include(application => application.ApplicationType)
            .OrderBy(application => application.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Application?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Tracked so the service can update the entity and save its changes.
        return _context.Applications
            .Include(application => application.ApplicationType)
            .FirstOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public Task<List<ApplicationType>> GetTypesAsync(CancellationToken cancellationToken = default)
    {
        return _context.ApplicationTypes.AsNoTracking()
            .OrderBy(type => type.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<ApplicationType?> GetTypeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.ApplicationTypes.FirstOrDefaultAsync(type => type.Id == id, cancellationToken);
    }

    public Task<bool> PersonExistsAsync(int personId, CancellationToken cancellationToken = default)
    {
        return _context.People.AnyAsync(person => person.Id == personId, cancellationToken);
    }

    public Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default)
    {
        return _context.Users.AnyAsync(user => user.Id == userId, cancellationToken);
    }

    public void Add(Application application) => _context.Applications.Add(application);

    public void Remove(Application application) => _context.Applications.Remove(application);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
