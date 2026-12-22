using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IDriverService
{
    Task<List<DriverResponse>> GetAllAsync(
        string? nationalNo,
        int actingUserId,
        CancellationToken cancellationToken = default);

    Task<DriverResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
}
