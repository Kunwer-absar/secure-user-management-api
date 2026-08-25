using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Domain.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(
        int page,
        int pageSize,
        string? search,
        RoleName? role,
        bool? isActive,
        CancellationToken ct = default
    );
    Task AddAsync(User user, CancellationToken ct = default);
}
