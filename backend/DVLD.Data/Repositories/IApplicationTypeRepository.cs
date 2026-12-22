using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IApplicationTypeRepository
{
    Task<List<ApplicationType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
