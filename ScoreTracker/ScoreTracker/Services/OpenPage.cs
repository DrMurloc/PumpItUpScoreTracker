using MediatR;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.JSInterop;

namespace ScoreTracker.Web.Services;

public sealed class OpenPage : CircuitHandler
{
    public bool IsClosed { get; private set; }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        IsClosed = true;
        return Task.CompletedTask;
    }

    public static async Task<T> AskAsync<T>(Func<ValueTask<T>> script)
    {
        try
        {
            return await script();
        }
        catch (JSDisconnectedException gone)
        {
            throw new ReaderLeftException(gone);
        }
    }

    public static Task TellAsync(Func<ValueTask> script) => AskAsync(async () =>
    {
        await script();
        return true;
    });
}

public sealed class ReaderLeftException(Exception gone) : OperationCanceledException("The reader closed the page", gone);

public sealed class MediatorOfAPage(IServiceProvider services, INotificationPublisher publisher, OpenPage page) : Mediator(services, publisher), IMediator
{
    Task<TResponse> ISender.Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken) => WhileOpenAsync(() => Send(request, cancellationToken));

    Task ISender.Send<TRequest>(TRequest request, CancellationToken cancellationToken) => WhileOpenAsync(async () =>
    {
        await Send(request, cancellationToken);
        return true;
    });

    private async Task<T> WhileOpenAsync<T>(Func<Task<T>> work)
    {
        try
        {
            return await work();
        }
        catch (ObjectDisposedException gone) when (page.IsClosed)
        {
            throw new ReaderLeftException(gone);
        }
    }
}

public sealed class LoggerOfAPage<T>(ILoggerFactory loggers) : ILogger<T>
{
    private readonly Logger<T> _logger = new(loggers);

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => ((ILogger)_logger).BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => ((ILogger)_logger).IsEnabled(logLevel);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (exception is not (ReaderLeftException or JSDisconnectedException)) ((ILogger)_logger).Log(logLevel, eventId, state, exception, formatter);
    }
}
