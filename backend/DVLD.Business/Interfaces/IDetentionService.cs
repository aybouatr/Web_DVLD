using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IDetentionService
{
    Task<List<DetentionResponse>> GetAllAsync(
        int? licenseId,
        bool? isReleased,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<DetentionResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<DetentionResponse> DetainAsync(
        DetentionRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task ReleaseAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
}