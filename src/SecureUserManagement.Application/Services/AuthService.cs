using SecureUserManagement.Application.Abstractions;
using SecureUserManagement.Application.Common;
using SecureUserManagement.Application.DTOs;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;
using SecureUserManagement.Domain.Repositories;

namespace SecureUserManagement.Application.Services;

public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refresh;
    private readonly IPasswordResetTokenRepository _resets;
    private readonly IAuthenticationEventRepository _events;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _passwords;
    private readonly ITokenService _tokens;
    private readonly IAuthContext _ctx;

    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refresh,
        IPasswordResetTokenRepository resets,
        IAuthenticationEventRepository events,
        IUnitOfWork uow,
        IPasswordHasher passwords,
        ITokenService tokens,
        IAuthContext ctx
    )
    {
        _users = users;
        _refresh = refresh;
        _resets = resets;
        _events = events;
        _uow = uow;
        _passwords = passwords;
        _tokens = tokens;
        _ctx = ctx;
    }

    public async Task<TokenResponse> LoginAsync(
        LoginRequest request,
        CancellationToken ct = default
    )
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email, ct);
        if (
            user is null
            || !user.IsActive
            || !_passwords.Verify(user.PasswordHash, request.Password)
        )
        {
            await LogAsync(
                user?.Id,
                email,
                AuthEventType.LoginFailed,
                "Invalid credentials or inactive account.",
                ct
            );
            await _uow.SaveChangesAsync(ct);
            throw new UnauthorizedException();
        }
        var result = await IssueTokensAsync(user, ct);
        await LogAsync(user.Id, email, AuthEventType.LoginSucceeded, null, ct);
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    public async Task<TokenResponse> RefreshAsync(
        RefreshRequest request,
        CancellationToken ct = default
    )
    {
        var hash = _tokens.HashToken(request.RefreshToken);
        var existing = await _refresh.GetByHashAsync(hash, ct);
        if (existing is null || !existing.IsActive)
            throw new UnauthorizedException("Invalid refresh token.");
        var user = existing.User;
        if (!user.IsActive)
            throw new UnauthorizedException("Account is inactive.");
        var newRaw = _tokens.CreateOpaqueToken();
        var newHash = _tokens.HashToken(newRaw);
        existing.RevokedAtUtc = DateTime.UtcNow;
        existing.ReplacedByTokenHash = newHash;
        await _refresh.AddAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = newHash,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(_tokens.RefreshTokenDays),
            },
            ct
        );
        var roles = user.UserRoles.Select(x => x.Role.Name.ToString()).ToArray();
        var access = _tokens.CreateAccessToken(user.Id, user.Email, roles);
        await LogAsync(user.Id, user.Email, AuthEventType.TokenRefreshed, null, ct);
        await _uow.SaveChangesAsync(ct);
        return new(access.Token, access.ExpiresAtUtc, newRaw);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        var existing = await _refresh.GetByHashAsync(_tokens.HashToken(request.RefreshToken), ct);
        if (existing is not null && existing.RevokedAtUtc is null)
        {
            existing.RevokedAtUtc = DateTime.UtcNow;
            await LogAsync(existing.UserId, existing.User.Email, AuthEventType.Logout, null, ct);
            await _uow.SaveChangesAsync(ct);
        }
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        bool exposeSimulationToken,
        CancellationToken ct = default
    )
    {
        var user = await _users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        string? raw = null;
        if (user is not null && user.IsActive)
        {
            raw = _tokens.CreateOpaqueToken();
            await _resets.AddAsync(
                new PasswordResetToken
                {
                    UserId = user.Id,
                    TokenHash = _tokens.HashToken(raw),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_tokens.PasswordResetMinutes),
                },
                ct
            );
            await LogAsync(user.Id, user.Email, AuthEventType.PasswordResetRequested, null, ct);
            await _uow.SaveChangesAsync(ct);
        }
        return new(
            "If the account exists, a password reset token has been generated.",
            exposeSimulationToken ? raw : null
        );
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken ct = default
    )
    {
        var token = await _resets.GetByHashAsync(_tokens.HashToken(request.Token), ct);
        if (token is null || token.UsedAtUtc is not null || token.ExpiresAtUtc <= DateTime.UtcNow)
            throw new ValidationException("Invalid or expired password reset token.");
        token.User.PasswordHash = _passwords.Hash(request.NewPassword);
        token.User.UpdatedAtUtc = DateTime.UtcNow;
        token.UsedAtUtc = DateTime.UtcNow;
        await _refresh.RevokeAllForUserAsync(token.UserId, ct);
        await LogAsync(
            token.UserId,
            token.User.Email,
            AuthEventType.PasswordResetCompleted,
            null,
            ct
        );
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<TokenResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var roles = user.UserRoles.Select(x => x.Role.Name.ToString()).ToArray();
        var access = _tokens.CreateAccessToken(user.Id, user.Email, roles);
        var raw = _tokens.CreateOpaqueToken();
        await _refresh.AddAsync(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = _tokens.HashToken(raw),
                ExpiresAtUtc = DateTime.UtcNow.AddDays(_tokens.RefreshTokenDays),
            },
            ct
        );
        return new(access.Token, access.ExpiresAtUtc, raw);
    }

    private Task LogAsync(
        Guid? userId,
        string? email,
        AuthEventType type,
        string? details,
        CancellationToken ct
    ) =>
        _events.AddAsync(
            new AuthenticationEvent
            {
                UserId = userId,
                Email = email,
                EventType = type,
                IpAddress = _ctx.IpAddress,
                Details = details,
            },
            ct
        );
}
