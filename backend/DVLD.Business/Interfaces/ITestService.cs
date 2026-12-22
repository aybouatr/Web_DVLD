using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface ITestService
{
    Task<List<TestResponse>> GetAllAsync(
        int? testId,
        int? appointmentId,
        int? testTypeId,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<TestResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<TestResponse> RecordAsync(
        TestRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}