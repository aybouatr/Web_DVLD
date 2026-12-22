using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface ITestAppointmentRepository : IActivityLogRepository
{
    Task<List<TestAppointment>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        int? testTypeId,
        bool? isLocked,
        CancellationToken cancellationToken = default);
    Task<TestAppointment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<LocalDrivingLicenseApplication?> GetLocalApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default);
    Task<Application?> GetApplicationAsync(
        int applicationNumber,
        CancellationToken cancellationToken = default);
    Task<ApplicationType?> GetApplicationTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasRequiredVerifiedDocumentsAsync(
        int personId,
        CancellationToken cancellationToken = default);
    Task<bool> HasPendingAppointmentAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default);
    Task<Test?> GetLatestTestAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default);
    void AddApplication(Application application);
    void AddAppointment(TestAppointment appointment);
}
