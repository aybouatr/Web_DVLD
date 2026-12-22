using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using DVLD.Business.DTOs;
using DVLD.Business.Exceptions;
using DVLD.Business.Options;
using DVLD.Business.Services;
using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DVLD.Business.Tests;

public class AuthServiceTests
{
    private const string Password = "Test-password-123";
    private static readonly string PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password);
    private readonly UserTestRepository _users = new();
    private readonly RefreshTokenTestRepository _tokens = new();
    private readonly ActivityLogTestRepository _activities = new();
    private readonly TestTimeProvider _clock = new();
    private readonly JwtOptions _options = new()
    {
        Issuer = "DVLD.Tests",
        Audience = "DVLD.Client.Tests",
        SigningKey = "Test-only-signing-key-with-at-least-32-bytes"
    };
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _users.Add(new User { UserName = "amine", PasswordHash = PasswordHash });
        _service = new AuthService(
            _users,
            _tokens,
            _activities,
            Microsoft.Extensions.Options.Options.Create(_options),
            _clock);
    }

    private Task<AuthResponse> Login(string userName = "amine", string password = Password) =>
        _service.LoginAsync(new LoginRequest { UserName = userName, Password = password });

    private static RefreshTokenRequest Request(string token) => new() { RefreshToken = token };

    [Theory]
    [InlineData("Employee")]
    [InlineData("Admin")]
    public async Task Login_ReturnsSignedJwt_AndStoresOnlyRefreshTokenHash(string role)
    {
        _users.Users[0].Role = role;
        var response = await Login("  amine  ");
        var stored = Assert.Single(_tokens.Tokens);
        var now = _clock.GetUtcNow().UtcDateTime;

        Assert.Equal(48, Convert.FromBase64String(response.RefreshToken).Length);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(response.RefreshToken))),
            stored.TokenHash);
        Assert.NotEqual(response.RefreshToken, stored.TokenHash);
        Assert.Equal(1, stored.UserId);
        Assert.Equal(now, stored.CreatedAt);
        Assert.Equal(now.AddDays(7), stored.ExpiresAt);
        Assert.Null(stored.RevokedAt);

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(response.AccessToken,
            new TokenValidationParameters
            {
                ValidIssuer = _options.Issuer,
                ValidAudience = _options.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                RoleClaimType = ClaimTypes.Role,
                LifetimeValidator = (notBefore, expires, _, _) => notBefore <= now && expires > now
            });
        Assert.True(validation.IsValid, validation.Exception?.ToString());
        Assert.Equal(now.AddMinutes(15), Assert.IsType<JsonWebToken>(validation.SecurityToken).ValidTo);
        Assert.Equal("1", validation.ClaimsIdentity.FindFirst("sub")?.Value);
        Assert.Equal("amine", validation.ClaimsIdentity.FindFirst("unique_name")?.Value);
        Assert.Equal(role, validation.ClaimsIdentity.FindFirst(ClaimTypes.Role)?.Value);
        Assert.True(new ClaimsPrincipal(validation.ClaimsIdentity).IsInRole(role));
        Assert.NotNull(validation.ClaimsIdentity.FindFirst("jti"));
        Assert.DoesNotContain("password", validation.Claims.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(_activities.Activities, activity =>
            activity.UserId == stored.UserId && activity.Action == "Authentication.Login");
    }

    [Theory]
    [InlineData("amine", "Wrong-password-123")]
    [InlineData("missing", Password)]
    [InlineData("", Password)]
    [InlineData("amine", "")]
    [InlineData("amine", "Test-password-123\0suffix")]
    public async Task Login_RejectsInvalidCredentials_WithoutIssuingTokens(string userName, string password)
    {
        var exception = await Assert.ThrowsAsync<AuthenticationException>(() => Login(userName, password));
        Assert.Equal("Invalid username or password.", exception.Message);
        Assert.Empty(_tokens.Tokens);
        if (userName == "amine" && password == "Wrong-password-123")
        {
            Assert.Contains(_activities.Activities, activity => activity.Action == "Authentication.LoginFailed");
        }
    }

    [Fact]
    public async Task Login_RejectsPasswordBeyondBcryptByteLimit()
    {
        await Assert.ThrowsAsync<AuthenticationException>(() => Login(password: new string('é', 37)));
        Assert.Empty(_tokens.Tokens);
    }

    [Fact]
    public async Task Login_RejectsInactiveUser_WithSameCredentialsError()
    {
        _users.Users[0].IsActive = false;
        var exception = await Assert.ThrowsAsync<AuthenticationException>(() => Login());
        Assert.Equal("Invalid username or password.", exception.Message);
        Assert.Empty(_tokens.Tokens);
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndRejectsReuse()
    {
        var login = await Login();
        _clock.Advance(TimeSpan.FromMinutes(1));
        _users.Users[0].Role = "Admin";
        var refreshed = await _service.RefreshAsync(Request(login.RefreshToken));

        Assert.NotEqual(login.AccessToken, refreshed.AccessToken);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.Equal("Admin", new JsonWebTokenHandler().ReadJsonWebToken(refreshed.AccessToken)
            .Claims.Single(claim => claim.Type == ClaimTypes.Role).Value);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, _tokens.Tokens[0].RevokedAt);
        Assert.Null(_tokens.Tokens[1].RevokedAt);
        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(login.RefreshToken)));
        Assert.Equal(2, _tokens.Tokens.Count);
        Assert.NotNull(await _service.RefreshAsync(Request(refreshed.RefreshToken)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task Refresh_RejectsExpiredToken_IncludingExactExpiry(int secondsBeforeExpiry)
    {
        var login = await Login();
        _tokens.Tokens[0].ExpiresAt = _clock.GetUtcNow().UtcDateTime.AddSeconds(secondsBeforeExpiry);
        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(login.RefreshToken)));
        Assert.Single(_tokens.Tokens);
        Assert.Null(_tokens.Tokens[0].RevokedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task Refresh_RejectsMalformedOrUnknownToken(string? token)
    {
        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(token!)));
        Assert.Empty(_tokens.Tokens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refresh_RejectsInactiveOrDeletedUser(bool deleted)
    {
        var login = await Login();
        if (deleted) _users.Users.Clear();
        else _users.Users[0].IsActive = false;

        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(login.RefreshToken)));
        Assert.Single(_tokens.Tokens);
    }

    [Fact]
    public async Task Refresh_RejectsConcurrentRotationConflict()
    {
        var login = await Login();
        _tokens.RejectRotation = true;
        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(login.RefreshToken)));
        Assert.Single(_tokens.Tokens);
    }

    [Fact]
    public async Task Logout_IsIdempotent_AndRevokesOnlyTheSuppliedToken()
    {
        var first = await Login();
        var second = await Login();
        await _service.LogoutAsync(Request(first.RefreshToken));
        var revokedAt = _tokens.Tokens[0].RevokedAt;
        _clock.Advance(TimeSpan.FromMinutes(1));
        await _service.LogoutAsync(Request(first.RefreshToken));
        await _service.LogoutAsync(Request(Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))));
        Assert.Equal(revokedAt, _tokens.Tokens[0].RevokedAt);
        await Assert.ThrowsAsync<AuthenticationException>(() => _service.RefreshAsync(Request(first.RefreshToken)));
        Assert.NotNull(await _service.RefreshAsync(Request(second.RefreshToken)));
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan time) => _now += time;
    }

    private sealed class RefreshTokenTestRepository : IRefreshTokenRepository
    {
        public List<RefreshToken> Tokens { get; } = new();
        public bool RejectRotation { get; set; }

        public Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult(Tokens.SingleOrDefault(token => token.TokenHash == tokenHash));

        public Task<bool> RotateAsync(RefreshToken token, RefreshToken replacement, DateTime revokedAt,
            CancellationToken cancellationToken = default)
        {
            if (RejectRotation || token.RevokedAt.HasValue) return Task.FromResult(false);
            token.RevokedAt = revokedAt;
            Tokens.Add(replacement);
            return Task.FromResult(true);
        }

        public Task RevokeAsync(string tokenHash, DateTime revokedAt, CancellationToken cancellationToken = default)
        {
            var token = Tokens.SingleOrDefault(token => token.TokenHash == tokenHash);
            if (token is not null) token.RevokedAt ??= revokedAt;
            return Task.CompletedTask;
        }
    }
}
