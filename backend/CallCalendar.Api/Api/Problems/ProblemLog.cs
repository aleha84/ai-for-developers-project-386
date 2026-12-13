using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Problems;

/// <summary>Problem result log messages.</summary>
internal static partial class ProblemLog
{
    [LoggerMessage(
        EventId = 9001,
        Level = LogLevel.Error,
        Message = "Business result failed with {ErrorCode}")]
    public static partial void UnexpectedBusinessResult(
        ILogger logger,
        Exception exception,
        string errorCode);
}
