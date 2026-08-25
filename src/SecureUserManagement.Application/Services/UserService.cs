using SecureUserManagement.Application.Abstractions;
using SecureUserManagement.Application.Common;
using SecureUserManagement.Application.DTOs;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;
using SecureUserManagement.Domain.Repositories;

namespace SecureUserManagement.Application.Services;

public sealed class UserService
{
    private readonly IUserRepository _users;
    private readonly IRoleRepository _roles;
    private readonly IRefreshTokenRepository _refresh;
    private readonly IAuthenticationEventRepository _events;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _passwords;
    private readonly IAuthContext _ctx;

    public UserService(
        IUserRepository users,
        IRoleRepository roles,
        IRefreshTokenRepository refresh,
        IAuthenticationEventRepository events,
        IUnitOfWork uow,
        IPasswordHasher passwords,
        IAuthContext ctx
    )
    {
        _users = users;
        _roles = roles;
        _refresh = refresh;
        _events = events;
        _uow = uow;
        _passwords = passwords;
        _ctx = ctx;
    }

    public async Task<UserResponse> CreateAsync(
        CreateUserRequest req,
        CancellationToken ct = default
    )
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await _users.EmailExistsAsync(email, ct))
            throw new ConflictException("A user with this email already exists.");
        var user = new User
        {
            Email = email,
            PasswordHash = _passwords.Hash(req.Password),
            FirstName = req.FirstName.Trim(),
            LastName = req.LastName.Trim(),
        };
        var wanted = (
            req.Roles is { Count: > 0 } ? req.Roles : new[] { RoleName.Viewer }
        ).Distinct();
        foreach (var roleName in wanted)
        {
            var role =
                await _roles.GetByNameAsync(roleName, ct)
                ?? throw new ValidationException($"Role '{roleName}' does not exist.");
            user.UserRoles.Add(new UserRole { User = user, Role = role });
        }
        await _users.AddAsync(user, ct);
        await _events.AddAsync(
            new AuthenticationEvent
            {
                UserId = user.Id,
                Email = user.Email,
                EventType = AuthEventType.UserRegistered,
                Details = string.Join(",", wanted.OrderBy(x => x).Select(x => x.ToString())),
                IpAddress = _ctx.IpAddress,
            },
            ct
        );
        await _uow.SaveChangesAsync(ct);
        return Map(user);
    }

    public async Task<UserResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        Map(await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found."));

    public async Task<PagedResult<UserResponse>> SearchAsync(
        UserQuery q,
        CancellationToken ct = default
    )
    {
        if (q.Page < 1 || q.PageSize < 1 || q.PageSize > 100)
            throw new ValidationException(
                "Page must be >= 1 and pageSize must be between 1 and 100."
            );
        var (items, total) = await _users.SearchAsync(
            q.Page,
            q.PageSize,
            q.Search,
            q.Role,
            q.IsActive,
            ct
        );
        return new(items.Select(Map).ToArray(), q.Page, q.PageSize, total);
    }

    public async Task<UserResponse> UpdateProfileAsync(
        Guid id,
        UpdateProfileRequest req,
        CancellationToken ct = default
    )
    {
        var u = await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        u.FirstName = req.FirstName.Trim();
        u.LastName = req.LastName.Trim();
        u.UpdatedAtUtc = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
        return Map(u);
    }

    public async Task SetStatusAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var u = await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        u.IsActive = active;
        u.UpdatedAtUtc = DateTime.UtcNow;
        if (!active)
            await _refresh.RevokeAllForUserAsync(id, ct);
        await _events.AddAsync(
            new AuthenticationEvent
            {
                UserId = id,
                Email = u.Email,
                EventType = active
                    ? AuthEventType.AccountActivated
                    : AuthEventType.AccountDeactivated,
                IpAddress = _ctx.IpAddress,
            },
            ct
        );
        await _uow.SaveChangesAsync(ct);
    }

    public async Task AssignRoleAsync(Guid id, RoleName roleName, CancellationToken ct = default)
    {
        var u = await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        if (u.UserRoles.Any(x => x.Role.Name == roleName))
            return;
        var role =
            await _roles.GetByNameAsync(roleName, ct)
            ?? throw new ValidationException("Role not found.");
        u.UserRoles.Add(
            new UserRole
            {
                UserId = u.Id,
                RoleId = role.Id,
                User = u,
                Role = role,
            }
        );
        await _events.AddAsync(
            new AuthenticationEvent
            {
                UserId = id,
                Email = u.Email,
                EventType = AuthEventType.RoleAssigned,
                Details = roleName.ToString(),
                IpAddress = _ctx.IpAddress,
            },
            ct
        );
        await _uow.SaveChangesAsync(ct);
    }

    public async Task RemoveRoleAsync(Guid id, RoleName roleName, CancellationToken ct = default)
    {
        var u = await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        var link = u.UserRoles.FirstOrDefault(x => x.Role.Name == roleName);
        if (link is null)
            return;
        if (u.UserRoles.Count == 1)
            throw new ValidationException("A user must retain at least one role.");
        u.UserRoles.Remove(link);
        await _events.AddAsync(
            new AuthenticationEvent
            {
                UserId = id,
                Email = u.Email,
                EventType = AuthEventType.RoleRemoved,
                Details = roleName.ToString(),
                IpAddress = _ctx.IpAddress,
            },
            ct
        );
        await _uow.SaveChangesAsync(ct);
    }

    private static UserResponse Map(User u) =>
        new(
            u.Id,
            u.Email,
            u.FirstName,
            u.LastName,
            u.IsActive,
            u.UserRoles.Select(x => x.Role.Name.ToString()).OrderBy(x => x).ToArray(),
            u.CreatedAtUtc,
            u.UpdatedAtUtc
        );
}
