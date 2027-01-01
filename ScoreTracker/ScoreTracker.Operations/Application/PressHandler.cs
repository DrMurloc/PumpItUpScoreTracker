using MassTransit;
using MediatR;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;

namespace ScoreTracker.Operations.Application;

internal sealed class PressHandler(RunLog log, IBus bus) : IRequestHandler<PressCommand, Guid>
{
    public async Task<Guid> Handle(PressCommand request, CancellationToken cancellationToken)
    {
        var step = log.Begin(request.Button, RunKind.Press);
        await log.Do(step, async () =>
        {
            foreach (var message in request.Messages) await bus.Publish(message, cancellationToken);
        });
        return step.Run.Id;
    }
}
