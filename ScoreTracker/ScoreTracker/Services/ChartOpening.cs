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

namespace ScoreTracker.Web.Services;

public sealed record ChartOpened(SongLineRecord? Line, EndedRuns Runs, bool HasPlayed, RecordedPhoenixScore? Best,
    ScoreWorth? Worth, PeerStanding? Standing, ChartGoals? Goals);

public sealed class ChartOpening(IMediator mediator, ICurrentUserAccessor currentUser)
{
    public async Task<ChartOpened> Ask(Chart chart, MixEnum mix, CancellationToken cancellationToken = default)
    {
        var viewer = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        var best = viewer == null || mix.UsesLegacyScoring()
            ? null
            : await mediator.Send(new GetPhoenixRecordQuery(chart.Id, mix), cancellationToken);

        var song = Song(chart, mix, viewer, cancellationToken);
        var played = mediator.Send(new HasPlayedChartQuery(chart.Id), cancellationToken);
        var scores = Scores(chart, mix, viewer, best, cancellationToken);
        await Task.WhenAll(song, played, scores);

        var (line, runs) = await song;
        var (worths, peers) = await scores;
        var passed = best is { Score: not null, IsBroken: false } ? best.Score : null;
        return new ChartOpened(line, runs, await played, best,
            passed is { } own ? worths.ByScore.GetValueOrDefault(own) : null,
            passed is { } mine ? peers.Standings.GetValueOrDefault(mine) : null,
            ChartGoals.For(mix, chart.NoteCount, best, worths, peers));
    }

    private async Task<(SongLineRecord? Line, EndedRuns Runs)> Song(Chart chart, MixEnum mix, Guid? viewer,
        CancellationToken cancellationToken)
    {
        var line = await mediator.Send(new GetSongLineQuery(chart.Id, mix), cancellationToken);
        if (line is not { HasMarkers: true }) return (line, EndedRuns.None);

        var breaks = (await mediator.Send(new GetChartStageBreaksQuery(chart.Id, mix, viewer), cancellationToken)).Breaks;
        if (breaks.Count == 0) return (line, EndedRuns.None);

        var steps = await mediator.Send(new GetChartStepChartQuery(chart.Id, mix), cancellationToken);
        return (line, steps == null ? EndedRuns.None : EndedRuns.On(line.Hardest, EndedRuns.Place(steps, breaks)));
    }

    private async Task<(ScoreWorths Worths, ScoresAmongPeers Peers)> Scores(Chart chart, MixEnum mix, Guid? viewer,
        RecordedPhoenixScore? best, CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring()) return (ScoreWorths.None, ScoresAmongPeers.None);

        var scores = ChartGoals.ScoresToAskFor(mix).ToList();
        if (best is { Score: { } own, IsBroken: false }) scores.Add(own);
        var peers = await mediator.Send(new GetScoresAmongPeersQuery(mix, chart.Id, scores), cancellationToken);
        if (viewer is not { } me) return (ScoreWorths.None, peers);

        if (peers.JustAhead is { } ahead) scores.Add(ahead.ScoreToPass);
        return (await mediator.Send(new GetScoreWorthsQuery(me, chart.Id, mix, scores), cancellationToken), peers);
    }
}
