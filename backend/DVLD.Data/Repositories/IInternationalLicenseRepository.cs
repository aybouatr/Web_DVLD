using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IInternationalLicenseRepository : IActivityLogRepository
{
    Task<List<InternationalLicense>> GetAllAsync(
        int? internationalLicenseId,
        string? nationalNo,
        CancellationToken cancellationToken = default);
    Task<InternationalLicense?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<License?> GetDomesticLicenseAsync(int licenseId, CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetApplicationTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<InternationalLicenseSetting?> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<bool> HasActiveDetentionAsync(int licenseId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveInternationalLicenseAsync(int driverId, CancellationToken cancellationToken = default);
    void AddInternationalLicense(InternationalLicense license);
    void AddApplication(Application application);
}
