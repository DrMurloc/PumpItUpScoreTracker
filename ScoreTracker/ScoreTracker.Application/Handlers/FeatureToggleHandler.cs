using MassTransit;
using MediatR;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Application.Handlers;

public sealed class FeatureToggleHandler(
    IFeatureToggleRepository toggles,
    ICurrentUserAccessor currentUser,
    IDateTimeOffsetAccessor clock,
    IBus bus)
    : IRequestHandler<SetFeatureStateCommand>, IRequestHandler<GetFeatureTogglesQuery, IReadOnlyList<FeatureToggleRecord>>
{
    public async Task Handle(SetFeatureStateCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsLoggedInAsAdmin) throw new NotAuthorizedException("flip feature toggles");
        await toggles.SetState(request.Toggle, request.State, clock.Now, cancellationToken);
        await bus.Publish(new FeatureStateSetEvent(request.Toggle), cancellationToken);
    }

    public Task<IReadOnlyList<FeatureToggleRecord>> Handle(GetFeatureTogglesQuery request,
        CancellationToken cancellationToken)
    {
        return toggles.GetAll(cancellationToken);
    }
}
