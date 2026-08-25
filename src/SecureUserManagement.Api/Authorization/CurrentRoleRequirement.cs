using Microsoft.AspNetCore.Authorization;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Api.Authorization;

public sealed class CurrentRoleRequirement(params RoleName[] roles) : IAuthorizationRequirement
{
    public IReadOnlyCollection<RoleName> Roles { get; } = roles;
}
