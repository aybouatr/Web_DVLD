using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IDriverRepository
{
    Task<List<Driver>> GetAllAsync(
        string? nationalNo,
        CancellationToken cancellationToken = default);

    Task<Driver?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
