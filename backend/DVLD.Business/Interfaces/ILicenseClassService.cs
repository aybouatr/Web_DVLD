using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface ILicenseClassService
{
    Task<List<LicenseClassResponse>> GetAllAsync(
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<LicenseClassResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        int id,
        LicenseClassRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
