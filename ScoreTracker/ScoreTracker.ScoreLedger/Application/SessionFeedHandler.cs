using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SessionFeedHandler : IRequestHandler<GetRecentSessionsQuery, RecentSessionsPage>,
    IRequestHandler<GetSessionContainingQuery, RecentSessionsPage.SessionGroup?>,
    IRequestHandler<GetLatestSessionQuery, RecentSessionsPage.SessionGroup?>
{
    private readonly IScoreJournalRepository _journal;
    private readonly IUserReader _users;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IScoreReader _scores;

    public SessionFeedHandler(IScoreJournalRepository journal, IUserReader users, ICurrentUserAccessor currentUser,
        IScoreReader scores)
    {
        _journal = journal;
        _users = users;
        _currentUser = currentUser;
        _scores = scores;
    }

    public async Task<RecentSessionsPage> Handle(GetRecentSessionsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await CanRead(request.UserId, cancellationToken))
            return new RecentSessionsPage(0, Array.Empty<RecentSessionsPage.SessionGroup>());

        var (total, groups) = await _journal.GetSessionGroups(request.UserId,
            Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, GetRecentSessionsQuery.MaxPageSize),
            request.Before, cancellationToken);
        return new RecentSessionsPage(total, await ClassifyGroups(request.UserId, groups, cancellationToken));
    }

    public async Task<RecentSessionsPage.SessionGroup?> Handle(GetSessionContainingQuery request,
        CancellationToken cancellationToken)
    {
        if (!await CanRead(request.UserId, cancellationToken)) return null;

        return await Classified(request.UserId,
            await _journal.GetSessionGroupContaining(request.UserId, request.SessionId, cancellationToken),
            cancellationToken);
    }

    public async Task<RecentSessionsPage.SessionGroup?> Handle(GetLatestSessionQuery request,
        CancellationToken cancellationToken)
    {
        if (!await CanRead(request.UserId, cancellationToken)) return null;

        return await Classified(request.UserId,
            await _journal.GetLatestSessionGroup(request.UserId, request.Mix, cancellationToken), cancellationToken);
    }

    private async Task<RecentSessionsPage.SessionGroup?> Classified(Guid userId, JournalSessionRows? group,
        CancellationToken cancellationToken)
    {
        return group == null
            ? null
            : (await ClassifyGroups(userId, new[] { group }, cancellationToken)).FirstOrDefault();
    }

    private async Task<bool> CanRead(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _users.GetUser(userId, cancellationToken);
        var isOwner = _currentUser.IsLoggedIn && _currentUser.User.Id == userId;
        return user is { IsPublic: true } || isOwner;
    }

    private async Task<IReadOnlyList<RecentSessionsPage.SessionGroup>> ClassifyGroups(Guid userId,
        IReadOnlyList<JournalSessionRows> groups, CancellationToken cancellationToken)
    {
        var chartIds = groups.SelectMany(g => g.Rows).Select(r => r.ChartId).Distinct().ToArray();
        var histories = (await _journal.GetChartHistories(userId, chartIds,
                cancellationToken))
            .GroupBy(r => r.ChartId)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.OccurredAt).ToArray());

        var anyNewPass = groups.Any(g => g.Rows.Any(r => !r.IsBroken
            && Classify(r, History(histories, r)).Classification == ScoreEventClassification.NewPass));
        var xxCleared = anyNewPass
            ? (await _scores.GetBestXXAttempts(userId, cancellationToken))
                .Where(a => a.BestAttempt is { IsBroken: false })
                .Select(a => a.Chart.Id).ToHashSet()
            : new HashSet<Guid>();

        return groups.Where(g => g.Rows.Count > 0).Select(g => new RecentSessionsPage.SessionGroup(
                g.SessionId,
                g.SessionIds,
                g.Day,
                g.Mix,
                DominantSource(g.Rows),
                g.Rows.Min(r => r.OccurredAt),
                g.Rows.Max(r => r.OccurredAt),
                g.Rows.OrderByDescending(r => r.OccurredAt)
                    .Select(r => Classify(r, History(histories, r), xxCleared))
                    .ToArray()))
            .ToArray();
    }

    private static ScoreJournalEntry[] History(IReadOnlyDictionary<Guid, ScoreJournalEntry[]> histories,
        ScoreJournalEntry row)
    {
        return histories.GetValueOrDefault(row.ChartId, Array.Empty<ScoreJournalEntry>());
    }

    private static string DominantSource(IReadOnlyList<ScoreJournalEntry> rows)
    {
        return rows.GroupBy(r => r.Source).OrderByDescending(g => g.Count()).First().Key;
    }

    private static RecentSessionsPage.ScoreEventRecord Classify(ScoreJournalEntry row,
        ScoreJournalEntry[] chartHistory, IReadOnlySet<Guid>? xxCleared = null)
    {
        var prior = chartHistory
            .Where(h => h.IsBest && h.Mix == row.Mix && h.OccurredAt < row.OccurredAt)
            .ToArray();
        var passes = prior.Where(p => !p.IsBroken).ToArray();
        var priorBest = passes.Where(p => p.Score != null).Select(p => (int?)(int)p.Score!.Value).Max();
        var priorPassed = passes.Length > 0;
        var priorBestPlate = passes.Where(p => p.Plate != null).Select(p => p.Plate).Max();
        var classification = ClassifyRow(row, priorPassed, priorBest, priorBestPlate);

        var isReclear = classification == ScoreEventClassification.NewPass
                        && (chartHistory.Any(h => h.IsBest && h.Mix != row.Mix && !h.IsBroken)
                            || (xxCleared?.Contains(row.ChartId) ?? false));

        return new RecentSessionsPage.ScoreEventRecord(row.ChartId, row.OccurredAt,
            row.Score == null ? null : (int)row.Score.Value, row.Plate?.ToString(), row.IsBroken, row.Source,
            row.SessionId, classification,
            priorBest,
            isReclear, row.IsStageBroken, row.Judgements?.NoteCount, row.Judgements,
            row.Cause.IsNonLifebarBreak, row.Cause.PassPlate?.GetName(), row.Cause.PassGrade?.GetName(),
            row.Cause.IsWalkOff, PlayNumber(row, chartHistory));
    }

    private static int PlayNumber(ScoreJournalEntry row, ScoreJournalEntry[] chartHistory)
    {
        return chartHistory.Count(h => h.Mix == row.Mix && h.OccurredAt <= row.OccurredAt);
    }

    private static ScoreEventClassification ClassifyRow(ScoreJournalEntry row, bool priorPassed, int? priorBest,
        PhoenixPlate? priorBestPlate)
    {
        if (!row.IsBest) return ScoreEventClassification.Played;
        if (row.IsBroken) return ScoreEventClassification.Break;
        if (!priorPassed) return ScoreEventClassification.NewPass;
        if (row.Score == null) return ScoreEventClassification.Played;
        var score = (int)row.Score.Value;
        if (priorBest == null || score > priorBest || (score == priorBest && row.Plate > priorBestPlate))
            return ScoreEventClassification.Upscore;
        return ScoreEventClassification.Played;
    }
}
