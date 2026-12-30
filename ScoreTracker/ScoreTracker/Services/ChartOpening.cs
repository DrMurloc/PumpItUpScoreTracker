using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public sealed record OwnBest(RecordedPhoenixScore? InPoints, XXChartAttempt? InLetters)
{
    public static OwnBest None { get; } = new(null, null);
}

public sealed record BestAmongOthers(ScoreWorth? Worth, PeerStanding? Standing, ChartGoals? Goals)
{
    public double LeftToGain { get; init; }
}

public sealed class ChartOpening(IMediator mediator, ICurrentUserAccessor currentUser)
{
    private Guid? Viewer => currentUser.IsLoggedIn ? currentUser.User.Id : null;

    public async Task<SongLineRecord?> Line(Chart chart, MixEnum mix, CancellationToken cancellationToken = default)
    {
        return await mediator.Send(new GetSongLineQuery(chart.Id, mix), cancellationToken);
    }

    public async Task<EndedRuns> Runs(Chart chart, MixEnum mix, SongLineRecord? line,
        CancellationToken cancellationToken = default)
    {
        if (line is not { HasMarkers: true }) return EndedRuns.None;

        var breaks = (await mediator.Send(new GetChartStageBreaksQuery(chart.Id, mix, Viewer), cancellationToken)).Breaks;
        if (breaks.Count == 0) return EndedRuns.None;

        var steps = await mediator.Send(new GetChartStepChartQuery(chart.Id, mix), cancellationToken);
        return steps == null ? EndedRuns.None : EndedRuns.On(line.Hardest, EndedRuns.Place(steps, breaks));
    }

    public async Task<bool> HasPlayed(Chart chart, CancellationToken cancellationToken = default)
    {
        return Viewer != null && await mediator.Send(new HasPlayedChartQuery(chart.Id), cancellationToken);
    }

    public async Task<OwnBest> Best(Chart chart, MixEnum mix, CancellationToken cancellationToken = default)
    {
        if (Viewer == null) return OwnBest.None;
        return mix.UsesLegacyScoring()
            ? new OwnBest(null, (await mediator.Send(new GetXXBestChartAttemptQuery(chart.Id, mix), cancellationToken)).BestAttempt)
            : new OwnBest(await mediator.Send(new GetPhoenixRecordQuery(chart.Id, mix), cancellationToken), null);
    }

    public async Task<BestAmongOthers> AmongOthers(Chart chart, MixEnum mix, RecordedPhoenixScore? best,
        CancellationToken cancellationToken = default)
    {
        var (worths, peers) = await Scores(chart, mix, best, cancellationToken);
        var passed = best is { Score: not null, IsBroken: false } ? best.Score : null;
        return new BestAmongOthers(
            passed is { } own ? worths.ByScore.GetValueOrDefault(own) : null,
            passed is { } mine ? peers.Standings.GetValueOrDefault(mine) : null,
            ChartGoals.For(mix, chart.NoteCount, best, worths, peers))
        {
            LeftToGain = worths.ByScore.GetValueOrDefault(PhoenixScore.Max)?.Gain ?? 0
        };
    }

    private async Task<(ScoreWorths Worths, ScoresAmongPeers Peers)> Scores(Chart chart, MixEnum mix,
        RecordedPhoenixScore? best, CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring()) return (ScoreWorths.None, ScoresAmongPeers.None);

        var scores = ChartGoals.ScoresToAskFor(mix).ToList();
        if (best is { Score: { } own, IsBroken: false }) scores.Add(own);
        var peers = await mediator.Send(new GetScoresAmongPeersQuery(mix, chart.Id, scores), cancellationToken);
        if (Viewer is not { } me) return (ScoreWorths.None, peers);

        if (peers.JustAhead is { } ahead) scores.Add(ahead.ScoreToPass);
        return (await mediator.Send(new GetScoreWorthsQuery(me, chart.Id, mix, scores), cancellationToken), peers);
    }
}
