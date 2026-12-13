using System.Diagnostics.CodeAnalysis;

namespace CallCalendar.Bll.Models;

/// <summary>Business operation result. Expected failures are values, not exceptions.</summary>
/// <typeparam name="T">Payload type.</typeparam>
public sealed class Result<T>
{
    internal Result(
        bool success,
        T? payload,
        string? message,
        string? errorCode,
        Exception? exception)
    {
        Success = success;
        Payload = payload;
        Message = message;
        ErrorCode = errorCode;
        Exception = exception;
    }

    /// <summary>Whether the operation succeeded.</summary>
    [MemberNotNullWhen(true, nameof(Payload))]
    public bool Success { get; }

    /// <summary>Operation payload, not <see langword="null"/> when <see cref="Success"/> is true.</summary>
    public T? Payload { get; }

    /// <summary>Safe human-readable failure message; <see langword="null"/> when the API problem catalog owns the detail.</summary>
    public string? Message { get; }

    /// <summary>Machine-readable failure code.</summary>
    public string? ErrorCode { get; }

    /// <summary>Unexpected exception, or <see langword="null"/> for expected failures.</summary>
    public Exception? Exception { get; }
}

/// <summary>Creates typed business operation results.</summary>
public static class Result
{
    /// <summary>Creates a successful result.</summary>
    public static Result<T> Ok<T>(T payload)
    {
        return new Result<T>(true, payload, null, null, null);
    }

    /// <summary>Creates an expected failure.</summary>
    public static Result<T> Failure<T>(string errorCode, string message)
    {
        return new Result<T>(false, default, message, errorCode, null);
    }

    /// <summary>
    /// Creates an expected failure whose guest-facing detail is owned by the API problem catalog.
    /// </summary>
    public static Result<T> Failure<T>(string errorCode)
    {
        return new Result<T>(false, default, null, errorCode, null);
    }

    /// <summary>Creates a validation failure.</summary>
    public static Result<T> Validation<T>(string message)
    {
        return Failure<T>("validation_failed", message);
    }

    /// <summary>Creates an unexpected failure.</summary>
    public static Result<T> Unexpected<T>(Exception exception)
    {
        return new Result<T>(
            false,
            default,
            "Произошла непредвиденная ошибка.",
            "internal_error",
            exception);
    }
}
