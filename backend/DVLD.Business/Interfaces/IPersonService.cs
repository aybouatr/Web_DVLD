using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IPersonService
{
    Task<List<PersonResponse>> GetAllAsync(int actingUserId, CancellationToken cancellationToken = default);
    Task<PersonResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<PersonResponse> CreateAsync(
        PersonRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(
        int id,
        PersonRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
}
