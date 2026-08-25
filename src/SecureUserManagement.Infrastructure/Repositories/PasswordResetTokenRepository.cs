using Microsoft.EntityFrameworkCore;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Repositories;
using SecureUserManagement.Infrastructure.Persistence;

namespace SecureUserManagement.Infrastructure.Repositories;

public sealed class PasswordResetTokenRepository(ApplicationDbContext db)
    : IPasswordResetTokenRepository
{
    public Task AddAsync(PasswordResetToken token, CancellationToken ct = default) =>
        db.PasswordResetTokens.AddAsync(token, ct).AsTask();

    public Task<PasswordResetToken?> GetByHashAsync(string hash, CancellationToken ct = default) =>
        db
            .PasswordResetTokens.Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
}
