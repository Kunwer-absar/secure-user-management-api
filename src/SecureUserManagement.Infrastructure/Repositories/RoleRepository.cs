using Microsoft.EntityFrameworkCore;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;
using SecureUserManagement.Domain.Repositories;
using SecureUserManagement.Infrastructure.Persistence;

namespace SecureUserManagement.Infrastructure.Repositories;

public sealed class RoleRepository(ApplicationDbContext db) : IRoleRepository
{
    public Task<Role?> GetByNameAsync(RoleName name, CancellationToken ct = default) =>
        db.Roles.FirstOrDefaultAsync(x => x.Name == name, ct);

    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct = default) =>
        await db.Roles.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
}
