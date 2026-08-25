using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SecureUserManagement.Api.Controllers;

[ApiController]
[Route("api/permissions-demo")]
public sealed class DemoPermissionsController : ControllerBase
{
    [Authorize(Policy = "DeveloperAccess")]
    [HttpGet("developer")]
    public object Developer() => new { message = "Developer permission granted." };

    [Authorize(Policy = "ReviewerAccess")]
    [HttpGet("review")]
    public object Reviewer() => new { message = "Data review permission granted." };

    [Authorize(Policy = "ReadAccess")]
    [HttpGet("read")]
    public object Read() => new { message = "Read permission granted." };
}
