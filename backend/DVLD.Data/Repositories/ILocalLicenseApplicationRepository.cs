using DVLD.Data.Entities;
using DVLD.Data.Enums;

namespace DVLD.Data.Repositories;

public interface ILocalLicenseApplicationRepository
{
    Task<List<LocalDrivingLicenseApplication>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        CancellationToken cancellationToken = default);

    Task<LocalDrivingLicenseApplication?> GetByApplicationNumberAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default);

    Task<Person?> GetPersonByIdAsync(int personId, CancellationToken cancellationToken = default);
    Task<LicenseClass?> GetLicenseClassByIdAsync(int licenseClassId, CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetApplicationTypeByIdAsync(int applicationTypeId,
        CancellationToken cancellationToken = default);

    Task<bool> HasLicenseForClassAsync(int personId, int licenseClassId,
        CancellationToken cancellationToken = default);

    Task<bool> HasUnfinishedApplicationAsync(int personId, int applicationTypeId, int? excludedApplicationNumber,
        CancellationToken cancellationToken = default);

    void Add(LocalDrivingLicenseApplication application);
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAndRecordActivityAsync(
        LocalDrivingLicenseApplication application,
        ActivityLog activity,
        CancellationToken cancellationToken = default);
}
