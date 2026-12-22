using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class LicenseClassRepository(DvldDbContext context) : ILicenseClassRepository
{
    public Task<List<LicenseClass>> GetAllAsync(CancellationToken cancellationToken = default) =>
        context.LicenseClasses.AsNoTracking().OrderBy(item => item.Id).ToListAsync(cancellationToken);

    public Task<LicenseClass?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.LicenseClasses.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public void AddActivity(ActivityLog activity) => context.ActivityLogs.Add(activity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default) =>
        ActivityLogRepositoryHelper.SaveChangesAndRecordActivityAsync(
            context, activity, recordId, cancellationToken);
}
