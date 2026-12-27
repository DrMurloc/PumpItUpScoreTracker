using MassTransit;
using MediatR;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Application;

internal sealed class PlacesSaga(ICommunityRepository communities, CommunityFinder finder, IMediator mediator)
    : IConsumer<UserUpdatedEvent>, IConsumer<FeatureStateSetEvent>
{
    public async Task Consume(ConsumeContext<UserUpdatedEvent> context)
    {
        var (account, cancellationToken) = (context.Message, context.CancellationToken);
        if (account.IsPublic)
            await PutIn(SystemCommunities.World, account.UserId, cancellationToken);
        else if (await communities.GetCommunityByName(SystemCommunities.World, cancellationToken) != null)
            await mediator.Send(new LeaveCommunityCommand(SystemCommunities.World, account.UserId), cancellationToken);

        var home = Places.LivedIn(account.Country, StateOf(account.State));
        if (finder.IsLive)
            foreach (var left in Places.LivedIn(account.CountryBefore, StateOf(account.StateBefore)).Except(home))
                if (await communities.FindPlace(left, cancellationToken) is { } place)
                    await mediator.Send(new LeaveCommunityCommand(place, account.UserId), cancellationToken);

        foreach (var place in home)
            if (Places.Named(place) is { IsCountry: false })
                await PutInBigRegionOrState(place, account.UserId, cancellationToken);
            else
                await PutIn(place, account.UserId, cancellationToken);
    }

    public async Task Consume(ConsumeContext<FeatureStateSetEvent> context)
    {
        if (context.Message.Toggle != FeatureToggle.CommunityMap) return;

        await communities.FillBigRegions(context.CancellationToken);
        if (finder.IsLive) await communities.GivePlacesTheirNames(context.CancellationToken);
    }

    private static UsState? StateOf(string? code)
    {
        return code == null ? null : UsState.From(code);
    }

    private async Task PutIn(Name name, Guid userId, CancellationToken cancellationToken)
    {
        if (await communities.GetCommunityByName(name, cancellationToken) == null)
            await Make(name, cancellationToken);

        await mediator.Send(new JoinCommunityCommand(name, null, userId), cancellationToken);
    }

    private async Task PutInBigRegionOrState(string place, Guid userId, CancellationToken cancellationToken)
    {
        if (await communities.FindPlace(place, cancellationToken) is not { } name)
        {
            name = finder.IsLive && !await IsTaken(place, cancellationToken) ? place : Places.NameUntilLive(place);
            if (await IsTaken(name, cancellationToken)) return;
            await Make(name, cancellationToken);
        }

        await mediator.Send(new JoinCommunityCommand(name, null, userId), cancellationToken);
    }

    private async Task<bool> IsTaken(Name name, CancellationToken cancellationToken)
    {
        return await communities.GetCommunityId(name, cancellationToken) != null;
    }

    private Task Make(Name name, CancellationToken cancellationToken)
    {
        return communities.SaveCommunity(new Community(name, Guid.Empty, CommunityPrivacyType.Public, true),
            cancellationToken);
    }
}
