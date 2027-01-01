using Microsoft.JSInterop;

namespace ScoreTracker.Web.Services;

public sealed class LogWithoutGoodbyes(LoggerFactory loggers) : ILoggerFactory
{
    private const string ACallToTheBrowser = "Microsoft.JSInterop.JSRuntime.InvokeAsync";

    public ILogger CreateLogger(string categoryName) => new Logger(loggers.CreateLogger(categoryName));

    public void AddProvider(ILoggerProvider provider) => loggers.AddProvider(provider);

    public void Dispose() => loggers.Dispose();

    private static bool IsAGoodbye(Exception? exception) => exception switch
    {
        ReaderLeftException or JSDisconnectedException => true,
        OperationCanceledException => exception.StackTrace?.Contains(ACallToTheBrowser, StringComparison.Ordinal) == true,
        AggregateException several => several.Flatten().InnerExceptions.All(IsAGoodbye),
        _ => false
    };

    private sealed class Logger(ILogger logger) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => logger.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => logger.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsAGoodbye(exception)) logger.Log(logLevel, eventId, state, exception, formatter);
        }
    }
}
