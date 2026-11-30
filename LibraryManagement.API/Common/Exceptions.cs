namespace LibraryManagement.API.Common;

/// <summary>Base class for expected, client-facing errors. Mapped to HTTP status codes by the global exception middleware.</summary>
public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class BadRequestException(string message) : AppException(message, 400);

public class UnauthorizedException(string message) : AppException(message, 401);

public class ForbiddenException(string message) : AppException(message, 403);

public class NotFoundException(string message) : AppException(message, 404);

public class ConflictException(string message) : AppException(message, 409);

/// <summary>A well-formed request that violates a library rule (limits, fines, expired membership, ...).</summary>
public class BusinessRuleException(string message) : AppException(message, 422);
