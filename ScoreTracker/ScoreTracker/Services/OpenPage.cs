using MediatR;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace ScoreTracker.Web.Services;

public sealed class OpenPage : CircuitHandler
{
    public bool IsClosed { get; private set; }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        IsClosed = true;
        return Task.CompletedTask;
    }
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
