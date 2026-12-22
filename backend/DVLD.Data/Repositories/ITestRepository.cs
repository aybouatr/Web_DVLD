using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface ITestRepository : IActivityLogRepository
{
    Task<List<Test>> GetAllAsync(
        int? testId,
        int? appointmentId,
        int? testTypeId,
        string? nationalNo,
        CancellationToken cancellationToken = default);
    Task<Test?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TestAppointment?> GetAppointmentAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<Test?> GetLatestTestAsync(
        int applicationId,
        int testTypeId,
        CancellationToken cancellationToken = default);
    void AddTest(Test test);
}
