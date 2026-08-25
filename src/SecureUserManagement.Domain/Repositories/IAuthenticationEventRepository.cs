using SecureUserManagement.Domain.Entities;

namespace SecureUserManagement.Domain.Repositories;

public interface IAuthenticationEventRepository
{
    Task AddAsync(AuthenticationEvent evt, CancellationToken ct = default);
    Task<IReadOnlyList<AuthenticationEvent>> GetRecentAsync(
        int take,
        CancellationToken ct = default
    );
}
