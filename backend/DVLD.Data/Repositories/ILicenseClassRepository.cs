using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface ILicenseClassRepository : IActivityLogRepository
{
    Task<List<LicenseClass>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LicenseClass?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
