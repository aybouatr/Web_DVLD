using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IActivityLogRepository
{
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAndRecordActivityAsync(
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken = default);
}
