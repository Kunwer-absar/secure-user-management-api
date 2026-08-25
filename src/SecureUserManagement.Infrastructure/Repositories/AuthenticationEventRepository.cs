using Microsoft.EntityFrameworkCore;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Repositories;
using SecureUserManagement.Infrastructure.Persistence;

namespace SecureUserManagement.Infrastructure.Repositories;

public sealed class AuthenticationEventRepository(ApplicationDbContext db)
    : IAuthenticationEventRepository
{
    public Task AddAsync(AuthenticationEvent evt, CancellationToken ct = default) =>
        db.AuthenticationEvents.AddAsync(evt, ct).AsTask();

    public async Task<IReadOnlyList<AuthenticationEvent>> GetRecentAsync(
        int take,
        CancellationToken ct = default
    ) =>
        await db
            .AuthenticationEvents.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);
}
