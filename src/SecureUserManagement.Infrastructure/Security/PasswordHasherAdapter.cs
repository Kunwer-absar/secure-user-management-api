using Microsoft.AspNetCore.Identity;
using SecureUserManagement.Application.Abstractions;

namespace SecureUserManagement.Infrastructure.Security;

public sealed class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(new object(), password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(new object(), hash, password)
        != PasswordVerificationResult.Failed;
}
