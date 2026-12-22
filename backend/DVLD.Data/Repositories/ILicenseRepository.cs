using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface ILicenseRepository
{
    Task<List<License>> GetAllAsync(
        int? licenseNumber,
        string? nationalNo,
        CancellationToken cancellationToken = default);

    Task<License?> GetByIdAsync(int licenseNumber, CancellationToken cancellationToken = default);
    Task<Application?> GetApplicationAsync(int applicationNumber, CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetApplicationTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default);
    Task<Driver?> GetDriverByPersonIdAsync(int personId, CancellationToken cancellationToken = default);
    Task<bool> HasLicenseForClassAsync(int personId, int licenseClassId,
        CancellationToken cancellationToken = default);
    Task<bool> HasUnfinishedApplicationAsync(
        int personId,
        int applicationTypeId,
        CancellationToken cancellationToken = default);
    Task<bool> HasActiveDetentionAsync(int licenseNumber, CancellationToken cancellationToken = default);
    Task<bool> HasPassedVisionTestAsync(int applicationNumber, CancellationToken cancellationToken = default);
    Task<bool> HasPassedRequiredTestsInSequenceAsync(
        int localApplicationId,
        CancellationToken cancellationToken = default);

    void AddDriver(Driver driver);
    void AddApplication(Application application);
    void AddLicense(License license);
    void AddActivity(ActivityLog activity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAndRecordActivityAsync(
        License license,
        ActivityLog activity,
        CancellationToken cancellationToken = default);
    Task<int> SaveApplicationAndRecordActivityAsync(
        Application application,
        ActivityLog activity,
        CancellationToken cancellationToken = default);
}