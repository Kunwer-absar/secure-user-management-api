using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureUserManagement.Application.Common;
using SecureUserManagement.Application.DTOs;
using SecureUserManagement.Application.Services;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(UserService users) : ControllerBase
{
    [Authorize(Policy = "ManageUsers")]
    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(
        CreateUserRequest request,
        CancellationToken ct
    )
    {
        var user = await users.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
    }

    [Authorize(Policy = "ReviewUsers")]
    [HttpGet]
    public Task<PagedResult<UserResponse>> Search(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] RoleName? role = null,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default
    ) => users.SearchAsync(new(page, pageSize, search, role, isActive), ct);

    [Authorize(Policy = "ReviewUsers")]
    [HttpGet("{id:guid}")]
    public Task<UserResponse> GetById(Guid id, CancellationToken ct) => users.GetAsync(id, ct);

    [Authorize(Policy = "ManageUsers")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(
        Guid id,
        SetAccountStatusRequest request,
        CancellationToken ct
    )
    {
        await users.SetStatusAsync(id, request.IsActive, ct);
        return NoContent();
    }

    [Authorize(Policy = "ManageUsers")]
    [HttpPost("{id:guid}/roles")]
    public async Task<IActionResult> AssignRole(Guid id, RoleRequest request, CancellationToken ct)
    {
        await users.AssignRoleAsync(id, request.Role, ct);
        return NoContent();
    }

    [Authorize(Policy = "ManageUsers")]
    [HttpDelete("{id:guid}/roles/{role}")]
    public async Task<IActionResult> RemoveRole(Guid id, RoleName role, CancellationToken ct)
    {
        await users.RemoveRoleAsync(id, role, ct);
        return NoContent();
    }
}
