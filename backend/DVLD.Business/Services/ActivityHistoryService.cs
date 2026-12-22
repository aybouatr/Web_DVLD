using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;

namespace DVLD.Business.Services;

public sealed class ActivityHistoryService(
    IActivityLogQueryRepository queryRepository,
    IActivityLogRepository activityRepository,
    TimeProvider timeProvider) : IActivityHistoryService
{
    public async Task<List<ActivityLogResponse>> GetAllAsync(
        int? userId,
        string? action,
        int? recordId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (userId is <= 0 || recordId is <= 0 || from > to)
        {
            throw new BusinessRuleException("The activity-history filters are invalid.");
        }

        var entries = await queryRepository.GetAllAsync(
            userId,
            string.IsNullOrWhiteSpace(action) ? null : action.Trim(),
            recordId,
            from,
            to,
            cancellationToken);

        activityRepository.AddActivity(new ActivityLog
        {
            UserId = actingUserId,
            Action = "ActivityHistory.List",
            OccurredAt = timeProvider.GetUtcNow().UtcDateTime
        });
        await activityRepository.SaveChangesAsync(cancellationToken);

        return entries.Select(entry => new ActivityLogResponse(
            entry.Id,
            entry.UserId,
            entry.Action,
            entry.RecordId,
            new DateTimeOffset(DateTime.SpecifyKind(entry.OccurredAt, DateTimeKind.Utc)))).ToList();
    }
}
