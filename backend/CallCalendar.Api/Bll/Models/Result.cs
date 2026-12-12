namespace CallCalendar.Bll.Models;

/// <summary>Business operation result. Expected failures are values, not exceptions.</summary>
/// <typeparam name="T">Payload type.</typeparam>
public sealed class Result<T>
{
    internal Result(
        bool success,
        T payload,
        string? message,
        string? errorCode,
        Exception? exception,
        IReadOnlyList<ResultError> errors)
    {
        Success = success;
        Payload = payload;
        Message = message;
        ErrorCode = errorCode;
        Exception = exception;
        Errors = errors;
    }

    /// <summary>Whether the operation succeeded.</summary>
    public bool Success { get; }

    /// <summary>Operation payload.</summary>
    public T Payload { get; }

    /// <summary>Safe human-readable failure message.</summary>
    public string? Message { get; }

    /// <summary>Machine-readable failure code.</summary>
    public string? ErrorCode { get; }

    /// <summary>Unexpected exception, or <see langword="null"/> for expected failures.</summary>
    public Exception? Exception { get; }

    /// <summary>Field-level validation errors.</summary>
    public IReadOnlyList<ResultError> Errors { get; }
}

/// <summary>Creates typed business operation results.</summary>
public static class Result
{
    /// <summary>Creates a successful result.</summary>
    public static Result<T> Ok<T>(T payload)
    {
        return new Result<T>(true, payload, null, null, null, []);
    }

    /// <summary>Creates an expected failure.</summary>
    public static Result<T> Failure<T>(
        string errorCode,
        string message,
        IReadOnlyList<ResultError>? errors = null)
    {
        return new Result<T>(false, default!, message, errorCode, null, errors ?? []);
    }

    /// <summary>Creates a validation failure.</summary>
    public static Result<T> Validation<T>(
        string message,
        IReadOnlyList<ResultError>? errors = null)
    {
        return Failure<T>("validation_failed", message, errors);
    }

    /// <summary>Creates an unexpected failure.</summary>
    public static Result<T> Unexpected<T>(Exception exception)
    {
        return new Result<T>(
            false,
            default!,
            "Произошла непредвиденная ошибка.",
            "internal_error",
            exception,
            []);
    }
}
