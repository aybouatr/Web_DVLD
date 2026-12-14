using DVLD.Data.Context;
using DVLD.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DVLD.Data.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly DvldDbContext _context;

    public RefreshTokenRepository(DvldDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return _context.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<bool> RotateAsync(RefreshToken currentToken, RefreshToken replacement, DateTime revokedAt,CancellationToken cancellationToken = default)
    {
        if (currentToken.RevokedAt.HasValue || currentToken.ExpiresAt <= revokedAt || currentToken.UserId != replacement.UserId)
        {
            return false;
        }

        _context.RefreshTokens.Attach(currentToken);

        currentToken.RevokedAt = revokedAt;
        _context.Entry(currentToken).Property(token => token.RevokedAt).IsModified = true;
        _context.RefreshTokens.Add(replacement);

        try
        {
            // SaveChanges wraps the revocation and insertion in one transaction.
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _context.Entry(currentToken).State = EntityState.Detached;
            _context.Entry(replacement).State = EntityState.Detached;
            return false;
        }
    }

    public async Task RevokeAsync(string tokenHash, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens
            .Where(token => token.TokenHash == tokenHash && token.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedAt, (DateTime?)revokedAt),
                cancellationToken);
    }
}
