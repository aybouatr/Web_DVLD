using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface ILicenseService
{
    Task<List<LicenseResponse>> GetAllAsync(
        int? licenseNumber,
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LicenseResponse> GetByLicenseNumberAsync(
        int licenseNumber,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LicenseResponse> IssueAsync(
        int applicationNumber,
        IssueLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<ApplicationResponse> CreateRenewalApplicationAsync(
        int licenseNumber,
        RenewLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LicenseResponse> IssueRenewalAsync(
        int applicationNumber,
        IssueLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<LicenseResponse> ReplaceAsync(
        int licenseNumber,
        ReplaceLicenseRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}