using System.ComponentModel.DataAnnotations;

namespace SecureUserManagement.Application.DTOs;

public sealed record LoginRequest(
    [param: Required, EmailAddress] string Email,
    [param: Required] string Password
);

public sealed record TokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken
);

public sealed record RefreshRequest([param: Required] string RefreshToken);

public sealed record LogoutRequest([param: Required] string RefreshToken);

public sealed record ForgotPasswordRequest([param: Required, EmailAddress] string Email);

public sealed record ForgotPasswordResponse(string Message, string? SimulationToken = null);

public sealed record ResetPasswordRequest(
    [param: Required] string Token,
    [param: Required, MinLength(12)] string NewPassword
);
