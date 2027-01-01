using Microsoft.Extensions.Logging;
using ScoreTracker.Operations.Application;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class LoggedErrors(CurrentStep current) : ILoggerProvider
{
    private const string Ours = "ScoreTracker.";
    private const string TheRunLogItself = "ScoreTracker.Operations.";

    public ILogger CreateLogger(string category) => new ErrorsOf(category, current);

    public void Dispose()
    {
    }

    private sealed class ErrorsOf(string category, CurrentStep current) : ILogger
    {
        private readonly bool _counts = category.StartsWith(Ours, StringComparison.Ordinal) && !category.StartsWith(TheRunLogItself, StringComparison.Ordinal);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => _counts && level is LogLevel.Error or LogLevel.Critical && current.Value != null;

        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(level)) current.Value?.Log(exception, formatter(state, exception), category);
        }
    }
}
