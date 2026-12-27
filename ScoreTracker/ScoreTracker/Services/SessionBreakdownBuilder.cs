using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;

namespace ScoreTracker.Web.Services;

public sealed class SessionBreakdownBuilder(IMediator mediator, IScoreReader ledger,
    IDateTimeOffsetAccessor clock)
{
    private const int TopChartsPerCard = 3;

    public async Task<SessionsPageModel> Build(Guid userId, Guid? selectedSessionId, int page, int pageSize,
        DateTimeOffset? before, CancellationToken cancellationToken)
    {
        var (feed, selected, undone) = await Select(userId, selectedSessionId, page, pageSize, before,
            cancellationToken);
        if (selected == null) return Empty;

        var sessions = await mediator.Send(new GetScoreSessionsQuery(userId), cancellationToken);
        var hardmode = await HardmodeIsOn(userId, cancellationToken);
        return new SessionsPageModel(
            await BuildOne(userId, selected, sessions, hardmode, cancellationToken),
            await BuildHistory(userId, feed.Groups, sessions, hardmode, cancellationToken),
            feed.TotalGroups, undone);
    }

    public async Task<SessionsPageModel> Reselect(SessionsPageModel current, Guid userId, Guid sessionId,
        int page, int pageSize, DateTimeOffset? before, CancellationToken cancellationToken)
    {
        var (_, selected, undone) = await Select(userId, sessionId, page, pageSize, before, cancellationToken);
        if (selected == null) return current;

        var sessions = await mediator.Send(new GetScoreSessionsQuery(userId), cancellationToken);
        return current with
        {
            Hero = await BuildOne(userId, selected, sessions, await HardmodeIsOn(userId, cancellationToken),
                cancellationToken),
            SelectedSessionWasUndone = undone
        };
    }

    public async Task<SessionsPageModel> Refilter(SessionsPageModel current, Guid userId, int page,
        int pageSize, DateTimeOffset? before, CancellationToken cancellationToken)
    {
        var feed = await mediator.Send(new GetRecentSessionsQuery(userId, page, pageSize, before),
            cancellationToken);
        var sessions = await mediator.Send(new GetScoreSessionsQuery(userId), cancellationToken);
        return current with
        {
            History = await BuildHistory(userId, feed.Groups, sessions,
                await HardmodeIsOn(userId, cancellationToken), cancellationToken),
            TotalGroups = feed.TotalGroups
        };
    }

    public async Task<SessionInShort?> Latest(Guid userId, MixEnum mix, CancellationToken cancellationToken)
    {
        var group = await mediator.Send(new GetLatestSessionQuery(userId, mix), cancellationToken);
        if (group == null) return null;

        var chartsRead = ChartsOf(group, cancellationToken);
        var highlightsRead = HighlightsOf(userId, group, cancellationToken);
        var milestonesRead = MilestonesOf(userId, group, cancellationToken);
        var phoenix1Read = Phoenix1Bests(userId, mix, ChartIdsOf(group), cancellationToken);
        return new SessionInShort(
            SessionMilestones.Collapse((await milestonesRead).Where(m => m.Kind != MilestoneKind.TitleProgress)),
            ScoresOf(group, await chartsRead, await highlightsRead, await phoenix1Read,
                new Dictionary<ScoreOnChart, PeerStanding>()));
    }

    private Task<bool> HardmodeIsOn(Guid userId, CancellationToken cancellationToken)
    {
        return HardmodeOptIn.Read(mediator, userId, cancellationToken);
    }

    private static readonly SessionsPageModel Empty =
        new(null, Array.Empty<SessionHistoryRow>(), 0, false);

    private async Task<(RecentSessionsPage Feed, RecentSessionsPage.SessionGroup? Selected, bool Undone)> Select(
        Guid userId, Guid? selectedSessionId, int page, int pageSize, DateTimeOffset? before,
        CancellationToken cancellationToken)
    {
        var feed = await mediator.Send(new GetRecentSessionsQuery(userId, page, pageSize, before),
            cancellationToken);
        if (selectedSessionId is not { } linkedId) return (feed, feed.Groups.FirstOrDefault(), false);

        var linked = feed.Groups.FirstOrDefault(g => g.SessionIds.Contains(linkedId))
                     ?? await mediator.Send(new GetSessionContainingQuery(userId, linkedId), cancellationToken);
        return linked != null
            ? (feed, linked, false)
            : (feed, feed.Groups.FirstOrDefault(), feed.Groups.Count > 0);
    }

    private async Task<SessionBreakdown> BuildOne(Guid userId, RecentSessionsPage.SessionGroup group,
        IReadOnlyList<ScoreSessionRecord> sessions, bool hardmode, CancellationToken cancellationToken)
    {
        var charts = await ChartsOf(group, cancellationToken);
        var highlights = await HighlightsOf(userId, group, cancellationToken);
        var milestones = await MilestonesOf(userId, group, cancellationToken);
        if (!hardmode)
        {
            highlights = highlights.Select(HardmodeVisibility.Strip).ToArray();
            milestones = HardmodeVisibility.Strip(milestones).ToArray();
        }

        var phoenix1 = await Phoenix1Bests(userId, group.Mix, ChartIdsOf(group), cancellationToken);
        var standings = await Standings(userId, group, cancellationToken);
        var scores = ScoresOf(group, charts, highlights, phoenix1, standings);

        var stats = await mediator.Send(new GetPlayerStatsQuery(userId, group.Mix), cancellationToken);
        var stored = StoredSessions(group, sessions);
        return new SessionBreakdown(group, stored, charts, scores,
            BuildCeremony(milestones, stats),
            SessionMilestones.Collapse(milestones.Where(m => m.Kind != MilestoneKind.TitleProgress)),
            BuildTitleBars(milestones),
            CaptureWindowOpen(stored),
            highlights.Length + milestones.Length,
            HardmodeTitleBars.From(group.Mix, milestones));
    }

    private static Guid[] ChartIdsOf(RecentSessionsPage.SessionGroup group)
    {
        return group.Rows.Select(r => r.ChartId).Distinct().ToArray();
    }

    private async Task<IReadOnlyDictionary<Guid, Chart>> ChartsOf(RecentSessionsPage.SessionGroup group,
        CancellationToken cancellationToken)
    {
        return (await mediator.Send(new GetChartsQuery(group.Mix, ChartIds: ChartIdsOf(group)), cancellationToken))
            .ToDictionary(c => c.Id);
    }

    private async Task<ScoreHighlightRecord[]> HighlightsOf(Guid userId, RecentSessionsPage.SessionGroup group,
        CancellationToken cancellationToken)
    {
        return group.SessionIds.Count == 0
            ? Array.Empty<ScoreHighlightRecord>()
            : (await mediator.Send(new GetScoreHighlightsForSessionsQuery(userId, group.SessionIds),
                cancellationToken)).ToArray();
    }

    private async Task<PlayerMilestoneRecord[]> MilestonesOf(Guid userId, RecentSessionsPage.SessionGroup group,
        CancellationToken cancellationToken)
    {
        return group.SessionIds.Count == 0
            ? Array.Empty<PlayerMilestoneRecord>()
            : (await mediator.Send(new GetPlayerMilestonesForSessionsQuery(userId, group.SessionIds),
                cancellationToken)).ToArray();
    }

    private static SessionScore[] ScoresOf(RecentSessionsPage.SessionGroup group,
        IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyList<ScoreHighlightRecord> highlights,
        IReadOnlyDictionary<Guid, int> phoenix1, IReadOnlyDictionary<ScoreOnChart, PeerStanding> standings)
    {
        var pinned = PinHighlights(group.Rows, highlights);
        return group.Rows
            .Select((r, index) => new SessionScore(r, charts.GetValueOrDefault(r.ChartId),
                pinned[index].Flags, pinned[index].Detail, Phoenix1Gain(r, phoenix1),
                r.Score is { } score && !r.IsBroken
                    ? standings.GetValueOrDefault(new ScoreOnChart(r.ChartId, score))
                    : null))
            .ToArray();
    }

    private static IReadOnlyList<ScoreSessionRecord> StoredSessions(RecentSessionsPage.SessionGroup group,
        IReadOnlyList<ScoreSessionRecord> sessions)
    {
        return sessions.Where(s => group.SessionIds.Contains(s.Id)).OrderBy(s => s.StartedAt).ToArray();
    }

    private async Task<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> Standings(Guid userId,
        RecentSessionsPage.SessionGroup group, CancellationToken cancellationToken)
    {
        var scores = group.Rows
            .Where(r => r.Score != null && !r.IsBroken)
            .Select(r => new ScoreOnChart(r.ChartId, r.Score!.Value))
            .Distinct()
            .ToArray();
        if (scores.Length == 0) return new Dictionary<ScoreOnChart, PeerStanding>();
        return await mediator.Send(new GetPeerStandingsForScoresQuery(group.Mix, scores, userId), cancellationToken);
    }

    private static readonly TimeSpan CaptureWindow = ScoreBatchPolicy.WorkExpectedWithin;

    private bool CaptureWindowOpen(IReadOnlyList<ScoreSessionRecord> stored)
    {
        return stored.Any(s => !s.IsAwaitingClose && clock.Now - s.LastActivityAt < CaptureWindow);
    }

    private async Task<IReadOnlyDictionary<Guid, int>> Phoenix1Bests(Guid userId, MixEnum mix,
        IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken)
    {
        if (mix != MixEnum.Phoenix2 || chartIds.Count == 0) return new Dictionary<Guid, int>();

        return (await ledger.GetPlayerScores(MixEnum.Phoenix, new[] { userId }, chartIds, cancellationToken))
            .Where(s => !s.IsBroken)
            .GroupBy(s => s.ChartId)
            .ToDictionary(g => g.Key, g => g.Max(s => (int)s.Score));
    }

    private static int? Phoenix1Gain(RecentSessionsPage.ScoreEventRecord row,
        IReadOnlyDictionary<Guid, int> phoenix1)
    {
        if (row.IsBroken || row.Score is not { } score) return null;
        if (!phoenix1.TryGetValue(row.ChartId, out var best)) return null;
        if (row.PreviousBest >= best) return null;

        return score > best ? score - best : null;
    }

    private static SessionCeremony BuildCeremony(IReadOnlyList<PlayerMilestoneRecord> milestones,
        PlayerStatsRecord stats)
    {
        (double? Old, double? New) Span(MilestoneKind kind)
        {
            var rows = milestones.Where(m => m.Kind == kind).OrderBy(m => m.OccurredAt).ToArray();
            return rows.Length == 0 ? (null, null) : (rows.First().OldValue, rows.Last().NewValue);
        }

        var pumbility = Span(MilestoneKind.PumbilityGain);
        var singles = Span(MilestoneKind.SinglesCompetitiveGain);
        var doubles = Span(MilestoneKind.DoublesCompetitiveGain);
        var rank = milestones.Where(m => m.Kind == MilestoneKind.OfficialPumbilityRank
                                         && m.Detail == OfficialPumbilityBoardNames.Combined)
            .OrderBy(m => m.OccurredAt).ToArray();

        return new SessionCeremony(stats.SkillRating, pumbility.Old, pumbility.New,
            singles.Old, singles.New, doubles.Old, doubles.New,
            stats.SinglesCompetitiveLevel, stats.DoublesCompetitiveLevel,
            stats.EstimatedPumbilityRank,
            rank.Length == 0 ? null : (int?)rank.First().OldValue,
            stats.PumbilityBoardAsOf);
    }

    private static IReadOnlyList<SessionTitleBarModel> BuildTitleBars(
        IReadOnlyList<PlayerMilestoneRecord> milestones)
    {
        return milestones
            .Where(m => m.Kind == MilestoneKind.TitleProgress && m.Detail != null && m.Title != null)
            .Select(m => (Milestone: m, Parts: m.Detail!.Split('|')))
            .Where(x => x.Parts.Length == 3)
            .GroupBy(x => x.Parts[0])
            .Select(scope =>
            {
                var ordered = scope.OrderBy(x => x.Milestone.OccurredAt).ToArray();
                var latest = ordered.Last();
                return new SessionTitleBarModel(scope.Key, latest.Milestone.Title!,
                    ordered.First().Milestone.OldValue ?? 0, latest.Milestone.NewValue ?? 0,
                    int.TryParse(latest.Parts[1], out var current) ? current : 0,
                    int.TryParse(latest.Parts[2], out var required) ? required : 0);
            })
            .OrderByDescending(b => b.NewPercent)
            .ToArray();
    }

    private async Task<IReadOnlyList<SessionHistoryRow>> BuildHistory(Guid userId,
        IReadOnlyList<RecentSessionsPage.SessionGroup> groups, IReadOnlyList<ScoreSessionRecord> sessions,
        bool hardmode, CancellationToken cancellationToken)
    {
        var charts = new Dictionary<Guid, Chart>();
        foreach (var byMix in groups.GroupBy(g => g.Mix))
        {
            var ids = byMix.SelectMany(g => g.Rows).Select(r => r.ChartId).Distinct().ToArray();
            if (ids.Length == 0) continue;
            foreach (var chart in await mediator.Send(new GetChartsQuery(byMix.Key, ChartIds: ids),
                         cancellationToken))
                charts[chart.Id] = chart;
        }

        var sessionIds = groups.SelectMany(g => g.SessionIds).Distinct().ToArray();
        var milestones = sessionIds.Length == 0
            ? Array.Empty<PlayerMilestoneRecord>()
            : (await mediator.Send(new GetPlayerMilestonesForSessionsQuery(userId, sessionIds), cancellationToken))
                .ToArray();
        if (!hardmode) milestones = HardmodeVisibility.Strip(milestones).ToArray();

        return groups.Select(g => ToHistoryRow(g, sessions, charts, milestones)).ToArray();
    }

    private static readonly MilestoneKind[] HeadlineOrder =
    {
        MilestoneKind.TitleCompleted, MilestoneKind.PumbilityGain, MilestoneKind.FolderPassLamp,
        MilestoneKind.FolderGradeLamp, MilestoneKind.FolderPlateLamp,
        MilestoneKind.HardmodePumbilityGain
    };

    private const int HeadlineCap = 2;

    private static SessionHistoryRow ToHistoryRow(RecentSessionsPage.SessionGroup group,
        IReadOnlyList<ScoreSessionRecord> sessions, IReadOnlyDictionary<Guid, Chart> charts,
        IReadOnlyList<PlayerMilestoneRecord> milestones)
    {
        var played = group.Rows
            .Select(r => charts.GetValueOrDefault(r.ChartId))
            .Where(c => c != null)
            .Select(c => c!)
            .DistinctBy(c => c.Id)
            .OrderByDescending(c => (int)c.Level)
            .ToArray();

        var headline = SessionMilestones.Collapse(milestones
                .Where(m => m.SessionId is { } id && group.SessionIds.Contains(id)))
            .Where(m => Array.IndexOf(HeadlineOrder, m.Kind) >= 0)
            .OrderBy(m => Array.IndexOf(HeadlineOrder, m.Kind))
            .Take(HeadlineCap)
            .ToArray();

        return new SessionHistoryRow(group.SessionId, group.Day, group.Mix, group.Source,
            group.Start, group.End,
            group.Rows.Count(r => r.Classification == ScoreEventClassification.NewPass),
            group.Rows.Count(r => r.Classification == ScoreEventClassification.Upscore),
            group.Rows.Count,
            played.Take(TopChartsPerCard).ToArray(),
            Math.Max(0, played.Length - TopChartsPerCard),
            LevelSpan(played),
            headline,
            SessionCards.Tags(StoredSessions(group, sessions)));
    }

    private static string LevelSpan(IReadOnlyList<Chart> played)
    {
        return string.Join(" · ", played
            .GroupBy(c => c.Type)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var low = g.Min(c => (int)c.Level);
                var high = g.Max(c => (int)c.Level);
                var tag = g.Key.GetShortHand();
                return low == high ? $"{tag}{low}" : $"{tag}{low}–{tag}{high}";
            }));
    }

    private static (HighlightFlags Flags, HighlightDetail? Detail)[] PinHighlights(
        IReadOnlyList<RecentSessionsPage.ScoreEventRecord> rows, IReadOnlyList<ScoreHighlightRecord> highlights)
    {
        var pinned = new (HighlightFlags Flags, HighlightDetail? Detail)[rows.Count];
        foreach (var chart in highlights.GroupBy(h => h.ChartId))
        {
            var earners = rows
                .Select((row, index) => (row, index))
                .Where(x => x.row.ChartId == chart.Key
                            && x.row.Classification is ScoreEventClassification.NewPass
                                or ScoreEventClassification.Upscore)
                .OrderBy(x => x.row.OccurredAt)
                .ToArray();
            if (earners.Length == 0) continue;

            var captured = chart.OrderBy(h => h.OccurredAt).ToArray();
            for (var i = 0; i < captured.Length; i++)
            {
                var at = earners[Math.Max(0, earners.Length - captured.Length + i)].index;
                pinned[at] = (pinned[at].Flags | captured[i].Flags,
                    RicherDetail(pinned[at].Detail, captured[i].Detail));
            }
        }

        return pinned;
    }

    private static HighlightDetail? RicherDetail(HighlightDetail? older, HighlightDetail? newer)
    {
        return DetailFields(newer) >= DetailFields(older) ? newer : older;
    }

    private static int DetailFields(HighlightDetail? detail)
    {
        if (detail == null) return 0;
        return new object?[]
        {
            detail.PumbilityRank, detail.FolderDebutOrdinal, detail.PeerCount, detail.PeerPercentile,
            detail.AttemptsBeforeClear, detail.OfficialPlace
        }.Count(x => x != null);
    }
}

[ExcludeFromCodeCoverage]
public sealed record SessionsPageModel(
    SessionBreakdown? Hero,
    IReadOnlyList<SessionHistoryRow> History,
    int TotalGroups,
    bool SelectedSessionWasUndone);
