using DVLD.Business.DTOs;
using DVLD.Data.Enums;

namespace DVLD.Business.Interfaces;

public interface ILocalLicenseApplicationService
{
    Task<List<LocalLicenseApplicationResponse>> GetAllAsync(
        int? applicationNumber,
        string? nationalNo,
        ApplicationStatus? status,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LocalLicenseApplicationResponse> GetByApplicationNumberAsync(
        int applicationNumber,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LocalLicenseApplicationResponse> CreateAsync(
        LocalLicenseApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LocalLicenseApplicationResponse> UpdateAsync(
        int applicationNumber,
        LocalLicenseApplicationRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task CancelAsync(int applicationNumber, int actingUserId,
        CancellationToken cancellationToken = default);
}
