using MediatR;

namespace ScoreTracker.SharedKernel.Messaging;

public interface IQuery<out TResult> : IRequest<TResult>
{
}
