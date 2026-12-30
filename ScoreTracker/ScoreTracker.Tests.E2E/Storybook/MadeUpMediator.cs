using MediatR;

namespace ScoreTracker.Tests.E2E.Storybook;

internal abstract class MadeUpMediator : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => Task.FromResult((TResponse)AnswerTo(request)!);

    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Hears(request) ? Task.CompletedTask : throw Nobody(request);

    public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw Nobody(request);

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw Nobody(request);

    public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw Nobody(request);

    public Task Publish(object notification, CancellationToken cancellationToken = default) => throw Nobody(notification);

    public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => throw Nobody(notification);

    protected static NotSupportedException Nobody(object request) => new($"Nobody made up an answer to {request.GetType().Name}.");

    protected abstract object? AnswerTo(object request);

    protected virtual bool Hears(object command) => false;
}
