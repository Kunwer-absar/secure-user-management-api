namespace SecureUserManagement.Application.Common;

public sealed class NotFoundException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

public sealed class UnauthorizedException(string message = "Authentication failed.")
    : Exception(message);

public sealed class ForbiddenException(
    string message = "You do not have permission to perform this action."
) : Exception(message);

public sealed class ValidationException(string message) : Exception(message);
