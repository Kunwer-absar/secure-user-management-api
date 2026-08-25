using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using SecureUserManagement.Domain.Repositories;

namespace SecureUserManagement.Api.Authorization;

public sealed class CurrentRoleHandler(IUserRepository users)
    : AuthorizationHandler<CurrentRoleRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CurrentRoleRequirement requirement
    )
    {
        var sub = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var id))
            return;
        var user = await users.GetByIdAsync(id);
        if (
            user?.IsActive == true
            && user.UserRoles.Any(ur => requirement.Roles.Contains(ur.Role.Name))
        )
            context.Succeed(requirement);
    }
}
