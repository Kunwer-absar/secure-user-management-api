namespace SecureUserManagement.Application.Abstractions;

public sealed record AccessTokenResult(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(
        Guid userId,
        string email,
        IReadOnlyCollection<string> roles
    );
    string CreateOpaqueToken();
    string HashToken(string token);
    int RefreshTokenDays { get; }
    int PasswordResetMinutes { get; }
}
