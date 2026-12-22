using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class ApplicationTypeRepository : IApplicationTypeRepository
{
    private readonly DvldDbContext _context;

    public ApplicationTypeRepository(DvldDbContext context) => _context = context;

    public Task<List<ApplicationType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _context.ApplicationTypes.AsNoTracking().OrderBy(type => type.Id).ToListAsync(cancellationToken);

    public Task<ApplicationType?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _context.ApplicationTypes.FirstOrDefaultAsync(type => type.Id == id, cancellationToken);

    public void AddActivity(ActivityLog activity) => _context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
