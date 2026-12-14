using DVLD.Data.Entities;

namespace DVLD.Data.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    Task<bool> RotateAsync(RefreshToken currentToken, RefreshToken replacement, DateTime revokedAt,
        CancellationToken cancellationToken = default);
    Task RevokeAsync(string tokenHash, DateTime revokedAt, CancellationToken cancellationToken = default);
}
