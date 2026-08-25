using SecureUserManagement.Domain.Entities;

namespace SecureUserManagement.Domain.Repositories;

public interface IPasswordResetTokenRepository
{
    Task AddAsync(PasswordResetToken token, CancellationToken ct = default);
    Task<PasswordResetToken?> GetByHashAsync(string hash, CancellationToken ct = default);
}
