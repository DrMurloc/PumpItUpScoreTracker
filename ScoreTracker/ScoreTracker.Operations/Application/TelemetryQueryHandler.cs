using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;

namespace ScoreTracker.Operations.Application;

internal sealed class TelemetryQueryHandler(TelemetryReader telemetry, ICurrentUserAccessor currentUser) : IRequestHandler<GetTelemetryQuery, TelemetryRecord?>
{
    public async Task<TelemetryRecord?> Handle(GetTelemetryQuery request, CancellationToken cancellationToken)
    {
        return currentUser.IsLoggedInAsAdmin ? await telemetry.Read(request.Again).WaitAsync(cancellationToken) : null;
    }
}
