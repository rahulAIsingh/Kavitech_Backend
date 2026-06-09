namespace CompanyTemplate.Core.DTOs;

/// <summary>
/// Standard error response. ALL API errors must use this shape.
/// Never return raw exception messages, stack traces, or SQL to the client.
/// </summary>
public class ApiError
{
    public bool Success { get; set; } = false;

    /// <summary>
    /// User-safe error message. Never include technical details.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Machine-readable error code (e.g., "VALIDATION_FAILED", "NOT_FOUND", "UNAUTHORIZED").
    /// </summary>
    public string Code { get; set; } = string.Empty;

    public string? CorrelationId { get; set; }

    /// <summary>
    /// Field-level validation errors (only for validation failures).
    /// </summary>
    public List<FieldError>? Errors { get; set; }

    public static ApiError Validation(string message, string field, string correlationId)
    {
        return new ApiError
        {
            Message = message,
            Code = "VALIDATION_FAILED",
            CorrelationId = correlationId,
            Errors = string.IsNullOrEmpty(field) ? null : new List<FieldError>
            {
                new() { Field = field, Message = message }
            }
        };
    }

    public static ApiError ValidationErrors(string message, List<FieldError> errors, string correlationId)
    {
        return new ApiError
        {
            Message = message,
            Code = "VALIDATION_FAILED",
            CorrelationId = correlationId,
            Errors = errors
        };
    }

    public static ApiError NotFound(string message, string correlationId)
    {
        return new ApiError
        {
            Message = message,
            Code = "NOT_FOUND",
            CorrelationId = correlationId
        };
    }

    public static ApiError Unauthorized(string correlationId)
    {
        return new ApiError
        {
            Message = "Invalid credentials.",
            Code = "UNAUTHORIZED",
            CorrelationId = correlationId
        };
    }

    public static ApiError Forbidden(string correlationId)
    {
        return new ApiError
        {
            Message = "You do not have permission to perform this action.",
            Code = "FORBIDDEN",
            CorrelationId = correlationId
        };
    }

    public static ApiError Internal(string correlationId)
    {
        return new ApiError
        {
            Message = "An unexpected error occurred. Please try again or contact support.",
            Code = "INTERNAL_ERROR",
            CorrelationId = correlationId
        };
    }

    public static ApiError Conflict(string message, string correlationId)
    {
        return new ApiError
        {
            Message = message,
            Code = "CONFLICT",
            CorrelationId = correlationId
        };
    }

    public static ApiError AccountLocked(string correlationId)
    {
        return new ApiError
        {
            Message = "Your account has been temporarily locked due to multiple failed login attempts. Please try again later.",
            Code = "ACCOUNT_LOCKED",
            CorrelationId = correlationId
        };
    }
}

public class FieldError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
