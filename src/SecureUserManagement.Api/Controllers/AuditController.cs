using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Repositories;

namespace SecureUserManagement.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Policy = "ManageUsers")]
public sealed class AuditController(IAuthenticationEventRepository events) : ControllerBase
{
    [HttpGet("authentication-events")]
    public Task<IReadOnlyList<AuthenticationEvent>> Recent(
        [FromQuery] int take = 100,
        CancellationToken ct = default
    ) => events.GetRecentAsync(take, ct);
}
