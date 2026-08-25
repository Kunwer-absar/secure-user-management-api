using SecureUserManagement.Application.Abstractions;

namespace SecureUserManagement.Api.Services;

public sealed class HttpAuthContext(IHttpContextAccessor accessor) : IAuthContext
{
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
}
