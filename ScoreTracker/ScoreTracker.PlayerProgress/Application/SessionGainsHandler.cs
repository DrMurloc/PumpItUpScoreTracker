using MediatR;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class SessionGainsHandler(
    IPlayerMilestoneRepository milestones,
    IPlayerHighlightRepository highlights)
    : IRequestHandler<GetSessionGainsQuery, IReadOnlyList<SessionGainsRecord>>,
        IRequestHandler<GetSessionWinsQuery, IReadOnlyList<SessionWinsRecord>>
{
    private static readonly MilestoneKind[] WithoutPumbility = [MilestoneKind.FolderPassLamp];

    private static readonly MilestoneKind[] WithPumbility =
    [
        MilestoneKind.FolderPassLamp, MilestoneKind.TitleCompleted, MilestoneKind.PumbilityGain,
        MilestoneKind.SinglesPumbilityGain, MilestoneKind.DoublesPumbilityGain
    ];

    public async Task<IReadOnlyList<SessionGainsRecord>> Handle(GetSessionGainsQuery request,
        CancellationToken cancellationToken)
    {
        var sums = await milestones.GetSessionSums(request.Mix, request.Since,
            request.Mix.HasPumbility() ? WithPumbility : WithoutPumbility,
            PlayerHighlightPolicy.DefaultTitleNames, cancellationToken);
        return sums.GroupBy(sum => (sum.UserId, sum.SessionId))
            .Select(session =>
            {
                var of = session.ToDictionary(sum => sum.Kind);
                var total = of.GetValueOrDefault(MilestoneKind.PumbilityGain);
                return new SessionGainsRecord(session.Key.UserId, session.Key.SessionId,
                    of.GetValueOrDefault(MilestoneKind.TitleCompleted)?.Titles ?? 0,
                    of.GetValueOrDefault(MilestoneKind.FolderPassLamp)?.Details ?? 0,
                    LevelsReached(request.Mix, total),
                    total?.Rose ?? 0,
                    of.GetValueOrDefault(MilestoneKind.SinglesPumbilityGain)?.Rose ?? 0,
                    of.GetValueOrDefault(MilestoneKind.DoublesPumbilityGain)?.Rose ?? 0);
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<SessionWinsRecord>> Handle(GetSessionWinsQuery request,
        CancellationToken cancellationToken)
    {
        return (await highlights.GetForSessions(request.Mix, request.Since, request.UserIds, request.EventIds,
                cancellationToken))
            .Select(entry => new SessionWinsRecord(entry.UserId, entry.SessionId!.Value, entry.OccurredAt, entry.Wins))
            .ToArray();
    }

    private static int LevelsReached(MixEnum mix, SessionMilestoneSum? pumbility)
    {
        return pumbility == null || !mix.UsesPhoenix2Pumbility()
            ? 0
            : Phoenix2PumbilityLevel.From(mix, pumbility.To).Index - Phoenix2PumbilityLevel.From(mix, pumbility.From).Index;
    }
}
