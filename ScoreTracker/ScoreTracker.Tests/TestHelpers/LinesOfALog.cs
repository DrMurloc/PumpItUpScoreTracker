using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class LinesOfALog<T> : ILogger<T>
{
    public List<(LogLevel Level, string Words)> Lines { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add((logLevel, formatter(state, exception)));
}
