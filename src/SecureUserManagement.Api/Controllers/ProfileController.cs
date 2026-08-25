using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureUserManagement.Application.DTOs;
using SecureUserManagement.Application.Services;

namespace SecureUserManagement.Api.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize(Policy = "ActiveAccount")]
public sealed class ProfileController(UserService users) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    [HttpGet]
    public Task<UserResponse> Get(CancellationToken ct) => users.GetAsync(UserId, ct);

    [HttpPut]
    public Task<UserResponse> Update(UpdateProfileRequest request, CancellationToken ct) =>
        users.UpdateProfileAsync(UserId, request, ct);
}
