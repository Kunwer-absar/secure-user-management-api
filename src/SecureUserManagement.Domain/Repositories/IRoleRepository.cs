using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Domain.Repositories;

public interface IRoleRepository
{
    Task<Role?> GetByNameAsync(RoleName name, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct = default);
}
