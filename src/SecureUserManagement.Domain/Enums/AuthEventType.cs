namespace SecureUserManagement.Domain.Enums;

public enum AuthEventType
{
    UserRegistered,
    LoginSucceeded,
    LoginFailed,
    Logout,
    TokenRefreshed,
    PasswordResetRequested,
    PasswordResetCompleted,
    AccountActivated,
    AccountDeactivated,
    RoleAssigned,
    RoleRemoved,
}
