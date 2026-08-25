using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Domain.Entities;

public sealed class AuthenticationEvent
{
    public long Id { get; set; }
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public AuthEventType EventType { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
