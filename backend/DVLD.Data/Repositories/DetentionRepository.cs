using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class DetentionRepository(DvldDbContext context) : IDetentionRepository
{
    public Task<List<DetainedLicense>> GetAllAsync(
        int? licenseId,
        bool? isReleased,
        CancellationToken cancellationToken = default)
    {
        var query = GetDetailsQuery().AsNoTracking();
        if (licenseId.HasValue)
        {
            query = query.Where(item => item.LicenseId == licenseId.Value);
        }

        if (isReleased.HasValue)
        {
            query = query.Where(item => item.IsReleased == isReleased.Value);
        }

        return query.OrderByDescending(item => item.DetainDate)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<DetainedLicense?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        GetDetailsQuery().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<License?> GetLicenseAsync(
        int licenseId,
        CancellationToken cancellationToken = default) =>
        context.Licenses
            .Include(item => item.Driver)
                .ThenInclude(item => item.Person)
            .Include(item => item.LicenseClass)
            .FirstOrDefaultAsync(item => item.Id == licenseId, cancellationToken);

    public Task<ApplicationType?> GetApplicationTypeAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        context.ApplicationTypes.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<bool> HasActiveDetentionAsync(
        int licenseId,
        CancellationToken cancellationToken = default) =>
        context.DetainedLicenses.AnyAsync(
            item => item.LicenseId == licenseId && !item.IsReleased,
            cancellationToken);

    public void AddDetention(DetainedLicense detention) => context.DetainedLicenses.Add(detention);
    public void AddApplication(Application application) => context.Applications.Add(application);
    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);

    private IQueryable<DetainedLicense> GetDetailsQuery() =>
        context.DetainedLicenses
            .Include(item => item.License)
                .ThenInclude(item => item.Driver)
                    .ThenInclude(item => item.Person)
            .Include(item => item.License)
                .ThenInclude(item => item.LicenseClass);
}
