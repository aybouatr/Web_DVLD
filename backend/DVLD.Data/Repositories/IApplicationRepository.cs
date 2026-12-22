using DVLD.Data.Entities;
using DVLD.Data.Enums;

namespace DVLD.Data.Repositories;

public interface IApplicationRepository
{
    Task<List<Application>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        CancellationToken cancellationToken = default);
    Task<Application?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetTypeByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> PersonExistsAsync(int personId, CancellationToken cancellationToken = default);
    Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default);
    Task<bool> HasUnfinishedApplicationAsync(
        int personId,
        int applicationTypeId,
        int? excludedApplicationId,
        CancellationToken cancellationToken = default);

    void Add(Application application);
    void Remove(Application application);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
