using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Interfaces;
using DVLD.Business.Options;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DVLD.Business.Services;

public class AuthService : IAuthService
{
    // Verify an unknown username against a real hash as well, to reduce timing differences.
    private static readonly string DummyPasswordHash = BCrypt.Net.BCrypt.HashPassword(
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IActivityLogRepository _activityLogs;
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IActivityLogRepository activityLogs,
        IOptions<JwtOptions> options,
        TimeProvider timeProvider)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _activityLogs = activityLogs;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrEmpty(request.Password) || Encoding.UTF8.GetByteCount(request.Password) > 72 || request.Password.Contains('\0'))
        {
            throw InvalidCredentials();
        }

        var user = await _users.GetByUserNameAsync(request.UserName.Trim(), cancellationToken);

        var passwordMatches = BCrypt.Net.BCrypt.Verify(request.Password, user?.PasswordHash ?? DummyPasswordHash);

        if (user is null || !passwordMatches || !user.IsActive)
        {
            if (user is not null)
            {
                await RecordActivityAsync("Authentication.LoginFailed", user.Id, cancellationToken);
            }

            throw InvalidCredentials();
        }

        var (response, refreshToken) = CreateTokens(user);
        await _refreshTokens.AddAsync(refreshToken, cancellationToken);
        await RecordActivityAsync("Authentication.Login", user.Id, cancellationToken);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidRefreshTokenFormat(request.RefreshToken))
        {
            throw InvalidRefreshToken();
        }

        var token = await _refreshTokens.GetByTokenHashAsync(HashToken(request.RefreshToken), cancellationToken);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (token is null || token.RevokedAt.HasValue || token.ExpiresAt <= now)
        {
            throw InvalidRefreshToken();
        }

        var user = await _users.GetByIdAsync(token.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw InvalidRefreshToken();
        }

        var (response, replacement) = CreateTokens(user);
        // Both changes commit together; a concurrent refresh or logout makes this fail.
        if (!await _refreshTokens.RotateAsync(token, replacement, now, cancellationToken))
        {
            throw InvalidRefreshToken();
        }

        await RecordActivityAsync("Authentication.Refresh", user.Id, cancellationToken);
        return response;
    }

    public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (IsValidRefreshTokenFormat(request.RefreshToken))
        {
            var token = await _refreshTokens.GetByTokenHashAsync(
                HashToken(request.RefreshToken),
                cancellationToken);
            await _refreshTokens.RevokeAsync(
                HashToken(request.RefreshToken),
                _timeProvider.GetUtcNow().UtcDateTime,
                cancellationToken);
            if (token is not null && !token.RevokedAt.HasValue)
            {
                await RecordActivityAsync("Authentication.Logout", token.UserId, cancellationToken);
            }
        }
    }

    private async Task RecordActivityAsync(
        string action,
        int userId,
        CancellationToken cancellationToken)
    {
        _activityLogs.AddActivity(new ActivityLog
        {
            UserId = userId,
            Action = action,
            OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
        });
        await _activityLogs.SaveChangesAsync(cancellationToken);
    }

    private (AuthResponse Response, RefreshToken RefreshToken) CreateTokens(User user)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var accessExpiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var refreshExpiresAt = now.AddDays(_options.RefreshTokenDays);
        var rawRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        
        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            }),
            IssuedAt = now,
            NotBefore = now,
            Expires = accessExpiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)), SecurityAlgorithms.HmacSha256)
        });

        return (new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = rawRefreshToken
        }, new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(rawRefreshToken),
            CreatedAt = now,
            ExpiresAt = refreshExpiresAt
        });
    }

    private static bool IsValidRefreshTokenFormat(string? token) =>
        token is { Length: 64 } && Convert.TryFromBase64String(token, new byte[48], out var bytesWritten) &&
        bytesWritten == 48;

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static AuthenticationException InvalidCredentials() => new("Invalid username or password.");
    private static AuthenticationException InvalidRefreshToken() => new("Invalid or expired refresh token.");
}
