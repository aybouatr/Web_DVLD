using DVLD.Data.Context;
using DVLD.Data.Entities;
using DVLD.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class ApplicationRepository : IApplicationRepository
{
    private readonly DvldDbContext _context;

    public ApplicationRepository(DvldDbContext context)
    {
        _context = context;
    }

    public Task<List<Application>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Applications
            .AsNoTracking()
            .Include(application => application.ApplicationType)
            .Include(application => application.ApplicantPerson)
            .AsQueryable();
        if (applicationNumber.HasValue)
        {
            query = query.Where(application => application.Id == applicationNumber.Value);
        }

        if (!string.IsNullOrWhiteSpace(nationalNo))
        {
            query = query.Where(application =>
                application.ApplicantPerson.NationalNO == nationalNo);
        }

        if (status.HasValue)
        {
            query = query.Where(application => application.Status == status.Value);
        }

        return query.OrderBy(application => application.Id).ToListAsync(cancellationToken);
    }

    public Task<Application?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _context.Applications
            .Include(application => application.ApplicationType)
            .FirstOrDefaultAsync(application => application.Id == id, cancellationToken);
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

    public Task<bool> HasUnfinishedApplicationAsync(
        int personId,
        int applicationTypeId,
        int? excludedApplicationId,
        CancellationToken cancellationToken = default) =>
        _context.Applications.AnyAsync(application =>
            application.ApplicantPersonId == personId
            && application.ApplicationTypeId == applicationTypeId
            && application.Status == ApplicationStatus.New
            && (!excludedApplicationId.HasValue || application.Id != excludedApplicationId.Value),
            cancellationToken);

    public void Add(Application application) => _context.Applications.Add(application);

    public void Remove(Application application) => _context.Applications.Remove(application);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
