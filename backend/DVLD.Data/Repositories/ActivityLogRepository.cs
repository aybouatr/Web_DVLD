using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class ActivityLogRepository(DvldDbContext context) :
    IActivityLogRepository,
    IActivityLogQueryRepository
{
    public Task<List<ActivityLog>> GetAllAsync(
        int? userId,
        string? action,
        int? recordId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = context.ActivityLogs.AsNoTracking().AsQueryable();
        if (userId.HasValue)
        {
            query = query.Where(activity => activity.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(activity => activity.Action == action);
        }

        if (recordId.HasValue)
        {
            query = query.Where(activity => activity.RecordId == recordId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(activity => activity.OccurredAt >= from.Value.UtcDateTime);
        }

        if (to.HasValue)
        {
            query = query.Where(activity => activity.OccurredAt <= to.Value.UtcDateTime);
        }

        return query
            .OrderByDescending(activity => activity.OccurredAt)
            .ThenByDescending(activity => activity.Id)
            .ToListAsync(cancellationToken);
    }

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
