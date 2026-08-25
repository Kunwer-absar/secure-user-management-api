using System.ComponentModel.DataAnnotations;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Application.DTOs;

public sealed record CreateUserRequest(
    [param: Required, EmailAddress] string Email,
    [param: Required, MinLength(12)] string Password,
    [param: Required, MaxLength(100)] string FirstName,
    [param: Required, MaxLength(100)] string LastName,
    IReadOnlyCollection<RoleName>? Roles
);

public sealed record UpdateProfileRequest(
    [param: Required, MaxLength(100)] string FirstName,
    [param: Required, MaxLength(100)] string LastName
);

public sealed record SetAccountStatusRequest(bool IsActive);

public sealed record RoleRequest(RoleName Role);

public sealed record UserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc
);

public sealed record UserQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    RoleName? Role = null,
    bool? IsActive = null
);
