using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IInternationalLicenseService
{
    Task<List<InternationalLicenseResponse>> GetAllAsync(
        int? internationalLicenseId,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<InternationalLicenseResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<InternationalLicenseResponse> IssueAsync(
        InternationalLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task CancelAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
    Task<InternationalLicenseSettingsResponse> GetSettingsAsync(
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateSettingsAsync(
        InternationalLicenseSettingsRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}