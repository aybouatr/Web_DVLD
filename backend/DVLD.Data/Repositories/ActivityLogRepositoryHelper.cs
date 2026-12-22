using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

internal static class ActivityLogRepositoryHelper
{
    public static async Task<int> SaveChangesAndRecordActivityAsync(
        DvldDbContext context,
        ActivityLog activity,
        Func<int?> recordId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var changes = await context.SaveChangesAsync(cancellationToken);
        activity.RecordId = recordId();
        context.ActivityLogs.Add(activity);
        changes += await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changes;
    }
}
