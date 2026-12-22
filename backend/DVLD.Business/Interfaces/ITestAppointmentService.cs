using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface ITestAppointmentService
{
    Task<List<TestAppointmentResponse>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        int? testTypeId,
        bool? isLocked,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<TestAppointmentResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<TestAppointmentResponse> CreateAsync(
        TestAppointmentRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
