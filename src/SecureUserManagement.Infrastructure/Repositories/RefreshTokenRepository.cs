using Microsoft.EntityFrameworkCore;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Repositories;
using SecureUserManagement.Infrastructure.Persistence;

namespace SecureUserManagement.Infrastructure.Repositories;

public sealed class RefreshTokenRepository(ApplicationDbContext db) : IRefreshTokenRepository
{
    public Task AddAsync(RefreshToken token, CancellationToken ct = default) =>
        db.RefreshTokens.AddAsync(token, ct).AsTask();

    public Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct = default) =>
        db
            .RefreshTokens.Include(x => x.User)
                .ThenInclude(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

    public async Task RevokeAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var tokens = await db
            .RefreshTokens.Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ToListAsync(ct);
        foreach (var t in tokens)
            t.RevokedAtUtc = DateTime.UtcNow;
    }
}
