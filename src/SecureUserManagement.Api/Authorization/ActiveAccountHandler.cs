using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using SecureUserManagement.Domain.Repositories;

namespace SecureUserManagement.Api.Authorization;

public sealed class ActiveAccountHandler(IUserRepository users)
    : AuthorizationHandler<ActiveAccountRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ActiveAccountRequirement requirement
    )
    {
        var sub = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (Guid.TryParse(sub, out var id))
        {
            var user = await users.GetByIdAsync(id);
            if (user?.IsActive == true)
                context.Succeed(requirement);
        }
    }
}
