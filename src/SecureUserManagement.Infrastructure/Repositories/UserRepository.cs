using Microsoft.EntityFrameworkCore;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;
using SecureUserManagement.Domain.Repositories;
using SecureUserManagement.Infrastructure.Persistence;

namespace SecureUserManagement.Infrastructure.Repositories;

public sealed class UserRepository(ApplicationDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db
            .Users.Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db
            .Users.Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Users.AnyAsync(x => x.Email == email, ct);

    public async Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(
        int page,
        int pageSize,
        string? search,
        RoleName? role,
        bool? isActive,
        CancellationToken ct = default
    )
    {
        IQueryable<User> q = db
            .Users.AsNoTracking()
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(x =>
                x.Email.ToLower().Contains(s)
                || x.FirstName.ToLower().Contains(s)
                || x.LastName.ToLower().Contains(s)
            );
        }
        if (role.HasValue)
            q = q.Where(x => x.UserRoles.Any(r => r.Role.Name == role.Value));
        if (isActive.HasValue)
            q = q.Where(x => x.IsActive == isActive.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task AddAsync(User user, CancellationToken ct = default) =>
        db.Users.AddAsync(user, ct).AsTask();
}
