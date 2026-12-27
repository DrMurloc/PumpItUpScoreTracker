using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetSessionHistoryHandler(
    IScoreJournalRepository journal,
    IScoreSessionRepository sessions,
    IChartRepository charts,
    IUserAccessService userAccess) : IRequestHandler<GetSessionHistoryQuery, SessionHistory>
{
    private static readonly Guid?[] NoStoredSession = { null };

    public async Task<SessionHistory> Handle(GetSessionHistoryQuery request, CancellationToken cancellationToken)
    {
        if (!await userAccess.HasAccessTo(request.UserId, cancellationToken)) return SessionHistory.Empty;

        var playing = journal.GetEveryPlay(request.UserId, request.Mix, cancellationToken);
        var passing = journal.GetChartsPassedOnOtherMixes(request.UserId, request.Mix, cancellationToken);
        var storing = sessions.ListFor(request.UserId, cancellationToken);
        var catalog = charts.GetCharts(request.Mix, cancellationToken: cancellationToken);
        await Task.WhenAll(playing, passing, storing, catalog);

        return Tell(request.Mix, await playing, await passing, (await storing).ToDictionary(session => session.Id),
            (await catalog).ToDictionary(chart => chart.Id));
    }

    private static SessionHistory Tell(MixEnum mix, IReadOnlyList<ScoreJournalEntry> plays,
        IReadOnlySet<Guid> passedOnOtherMixes, IReadOnlyDictionary<Guid, ScoreSessionRecord> stored,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        var rows = PlayClassifier.Classify(plays, passedOnOtherMixes).ToLookup(row => row.SessionId);
        var sums = new PlaySums(plays.Select(play => new KeptRow(play, StoredAs(play.SessionId)?.StartedAt)).ToArray(),
            charts);

        var before = rows.Contains(null) ? SessionOf(null, NoStoredSession) : null;
        var told = SessionFold.Fold(rows.Where(session => session.Key != null).Select(KeyOf))
            .OrderBy(session => session.End).ThenBy(session => session.Start).ThenBy(session => session.SessionId)
            .Select(session => SessionOf(session.SessionId, session.SessionIds.Select(id => (Guid?)id).ToArray()))
            .ToArray();
        return new SessionHistory(told, before, sums.PlaysCountSince);

        ScoreSessionRecord? StoredAs(Guid? sessionId)
        {
            return sessionId is { } id ? stored.GetValueOrDefault(id) : null;
        }

        StoredSessionKey KeyOf(IGrouping<Guid?, RecentSessionsPage.ScoreEventRecord> session)
        {
            return new StoredSessionKey(session.Key, null, mix, session.Min(row => row.OccurredAt),
                session.Max(row => row.OccurredAt),
                StoredAs(session.Key) is { } kept ? new ImportWindow(kept.StartedAt, kept.LastActivityAt) : null);
        }

        SessionHistory.Session SessionOf(Guid? sessionId, IReadOnlyCollection<Guid?> storedIds)
        {
            var oldestFirst = storedIds.SelectMany(id => rows[id])
                .OrderBy(row => row.OccurredAt).ThenBy(row => row.ChartId)
                .ToArray();
            var source = MostCommon(oldestFirst.Select(row => row.Source));
            return new SessionHistory.Session(
                new RecentSessionsPage.SessionGroup(sessionId, storedIds.OfType<Guid>().ToArray(), null, mix, source,
                    oldestFirst[0].OccurredAt, oldestFirst[^1].OccurredAt, Enumerable.Reverse(oldestFirst).ToArray()),
                MostCommon(oldestFirst.Where(row => row.Source == source)
                    .Select(row => StoredAs(row.SessionId)?.AccountTag)),
                sums.OfTheNext(storedIds));
        }
    }

    private static T MostCommon<T>(IEnumerable<T> each)
    {
        return each.GroupBy(one => one).OrderByDescending(same => same.Count()).First().Key;
    }
}
