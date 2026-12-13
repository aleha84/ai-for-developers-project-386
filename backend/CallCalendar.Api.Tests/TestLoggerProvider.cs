using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Tests;

/// <summary>Logger provider that captures entries for assertions.</summary>
internal sealed class TestLoggerProvider : ILoggerProvider
{
    /// <summary>Captured log entries in write order.</summary>
    public ConcurrentQueue<TestLogEntry> Entries { get; } = new();

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        return new TestLogger(categoryName, Entries);
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private sealed class TestLogger(
        string categoryName,
        ConcurrentQueue<TestLogEntry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue(new TestLogEntry(
                logLevel,
                categoryName,
                eventId,
                formatter(state, exception),
                exception));
        }
    }
}

/// <summary>One captured log entry.</summary>
internal sealed record TestLogEntry(
    LogLevel Level,
    string Category,
    EventId EventId,
    string Message,
    Exception? Exception);
