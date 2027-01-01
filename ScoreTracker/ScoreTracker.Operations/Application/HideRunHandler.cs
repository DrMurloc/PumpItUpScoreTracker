using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class HideRunHandler(IRunRepository runs, IDateTimeOffsetAccessor clock) : IRequestHandler<HideRunCommand>
{
    public Task Handle(HideRunCommand request, CancellationToken cancellationToken) => runs.Hide(request.Run, clock.Now, cancellationToken);
}
