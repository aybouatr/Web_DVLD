using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.IntegrationTests;

public class RefreshTokenRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public RefreshTokenRepositoryTests(PostgresFixture database) => _database = database;

    private async Task<RefreshToken> CreateToken()
    {
        await using var context = _database.CreateContext();
        var user = new User
        {
            UserName = Guid.NewGuid().ToString("N"), PasswordHash = "test-hash",
            Person = new Person
            {
                NationalNO = Guid.NewGuid().ToString("N")[..20], FirstName = "Amine", LastName = "Bennani",
                DateOfBirth = new DateTime(1995, 6, 15), Address = "10 Example Street", Phone = "0612345678",
                FK_NationalityCountry = 1
            }
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        var token = Token(user.Id);
        await new RefreshTokenRepository(context).AddAsync(token);
        return token;
    }

    private static RefreshToken Token(int userId) => new()
    {
        UserId = userId, TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
        CreatedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddDays(7)
    };

    [Fact]
    public async Task Rotation_RevokesOldToken_AndPersistsReplacement()
    {
        var token = await CreateToken();
        var replacement = Token(token.UserId);
        await using (var context = _database.CreateContext())
        {
            var repository = new RefreshTokenRepository(context);
            var stored = await repository.GetByTokenHashAsync(token.TokenHash);
            Assert.NotNull(stored);
            Assert.Empty(context.ChangeTracker.Entries());
            Assert.True(await repository.RotateAsync(stored, replacement, DateTime.UtcNow));
        }

        await using var verification = _database.CreateContext();
        Assert.NotNull((await verification.RefreshTokens.FindAsync(token.Id))!.RevokedAt);
        Assert.Null((await verification.RefreshTokens.SingleAsync(t => t.TokenHash == replacement.TokenHash)).RevokedAt);
    }

    [Fact]
    public async Task ConcurrentRotation_HasOneWinner_AndNoExtraReplacement()
    {
        var token = await CreateToken();
        await using var firstContext = _database.CreateContext();
        await using var secondContext = _database.CreateContext();
        var first = new RefreshTokenRepository(firstContext);
        var second = new RefreshTokenRepository(secondContext);
        var firstRead = await first.GetByTokenHashAsync(token.TokenHash);
        var secondRead = await second.GetByTokenHashAsync(token.TokenHash);
        var replacements = new[] { Token(token.UserId), Token(token.UserId) };

        var results = await Task.WhenAll(
            first.RotateAsync(firstRead!, replacements[0], DateTime.UtcNow),
            second.RotateAsync(secondRead!, replacements[1], DateTime.UtcNow));

        Assert.Single(results.Where(success => success));
        await using var verification = _database.CreateContext();
        Assert.Equal(2, await verification.RefreshTokens.CountAsync(t => t.UserId == token.UserId));
        Assert.Equal(1, await verification.RefreshTokens.CountAsync(t => t.UserId == token.UserId && t.RevokedAt == null));
    }

    [Fact]
    public async Task FailedReplacementInsert_RollsBackRevocation()
    {
        var token = await CreateToken();
        await using (var context = _database.CreateContext())
        {
            var repository = new RefreshTokenRepository(context);
            var stored = await repository.GetByTokenHashAsync(token.TokenHash);
            var replacement = Token(token.UserId);
            replacement.TokenHash = token.TokenHash;
            await Assert.ThrowsAsync<DbUpdateException>(() => repository.RotateAsync(stored!, replacement, DateTime.UtcNow));
        }

        await using var verification = _database.CreateContext();
        Assert.Null((await verification.RefreshTokens.FindAsync(token.Id))!.RevokedAt);
        Assert.Equal(1, await verification.RefreshTokens.CountAsync(t => t.UserId == token.UserId));
    }

    [Fact]
    public async Task Logout_PreventsAlreadyReadTokenFromRotating()
    {
        var token = await CreateToken();
        await using var staleContext = _database.CreateContext();
        var staleRepository = new RefreshTokenRepository(staleContext);
        var staleRead = await staleRepository.GetByTokenHashAsync(token.TokenHash);
        await using (var logoutContext = _database.CreateContext())
        {
            var repository = new RefreshTokenRepository(logoutContext);
            await repository.RevokeAsync(token.TokenHash, DateTime.UtcNow);
            await repository.RevokeAsync(token.TokenHash, DateTime.UtcNow);
        }

        Assert.False(await staleRepository.RotateAsync(staleRead!, Token(token.UserId), DateTime.UtcNow));
        await using var verification = _database.CreateContext();
        Assert.Equal(1, await verification.RefreshTokens.CountAsync(t => t.UserId == token.UserId));
    }

    [Fact]
    public async Task DeletingUser_CascadesToRefreshTokens()
    {
        var token = await CreateToken();
        await using (var context = _database.CreateContext())
        {
            context.Users.Remove((await context.Users.FindAsync(token.UserId))!);
            await context.SaveChangesAsync();
        }

        await using var verification = _database.CreateContext();
        Assert.Null(await verification.RefreshTokens.FindAsync(token.Id));
    }
}
