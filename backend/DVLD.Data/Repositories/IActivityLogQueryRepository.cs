using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IActivityLogQueryRepository
{
    Task<List<ActivityLog>> GetAllAsync(
        int? userId,
        string? action,
        int? recordId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);
}
