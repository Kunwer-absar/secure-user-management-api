namespace SecureUserManagement.Application.Abstractions;

public interface IAuthContext
{
    string? IpAddress { get; }
}
