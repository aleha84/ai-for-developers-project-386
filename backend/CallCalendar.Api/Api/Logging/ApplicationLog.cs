using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Logging;

/// <summary>Application lifecycle log messages.</summary>
internal static partial class ApplicationLog
{
    [LoggerMessage(
        EventId = 1101,
        Level = LogLevel.Information,
        Message = "Call calendar starting: environment {Environment}, port {Port}, storage in-memory (empty after restart)")]
    public static partial void Starting(ILogger logger, string environment, string port);

    [LoggerMessage(
        EventId = 1103,
        Level = LogLevel.Information,
        Message = "Call calendar started: {Urls}")]
    public static partial void Started(ILogger logger, string urls);

    [LoggerMessage(
        EventId = 1102,
        Level = LogLevel.Information,
        Message = "Call calendar stopping")]
    public static partial void Stopping(ILogger logger);
}
