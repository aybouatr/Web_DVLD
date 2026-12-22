using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IDetentionRepository : IActivityLogRepository
{
    Task<List<DetainedLicense>> GetAllAsync(
        int? licenseId,
        bool? isReleased,
        CancellationToken cancellationToken = default);
    Task<DetainedLicense?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<License?> GetLicenseAsync(int licenseId, CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetApplicationTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasActiveDetentionAsync(int licenseId, CancellationToken cancellationToken = default);
    void AddDetention(DetainedLicense detention);
    void AddApplication(Application application);
}
