using DVLD.Business.DTOs;

namespace DVLD.Business.Interfaces;

public interface IUserService
{
    Task<List<UserResponse>> GetAllAsync(int actingUserId, CancellationToken cancellationToken = default);
    Task<UserResponse> GetByIdAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<UserResponse> CreateAsync(
        UserRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(
        int id,
        UserRequest request,
        int actingUserId,
        CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default);
}
