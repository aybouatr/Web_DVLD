using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IActivityHistoryService
{
    Task<List<ActivityLogResponse>> GetAllAsync(
        int? userId,
        string? action,
        int? recordId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
