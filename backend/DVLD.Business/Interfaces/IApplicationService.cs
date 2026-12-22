using DVLD.Business.DTOs;
using DVLD.Data.Enums;

namespace DVLD.Business.Interfaces;

public interface IApplicationService
{
    Task<List<ApplicationResponse>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<ApplicationResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<ApplicationResponse> CreateAsync(
        ApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        int id,
        ApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
}
