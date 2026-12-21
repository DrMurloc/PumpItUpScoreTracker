using MassTransit;
using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Models.Titles.XX;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class TitleSaga : IRequestHandler<GetTitleProgressQuery, IEnumerable<TitleProgress>>,
    IConsumer<TitlesDetectedEvent>,
    IRequestHandler<TitleSaga.ProcessTitles>,
    IRequestHandler<TitleSaga.CaptureSessionTitles, TitleSaga.SessionTitlesResult>
{
    public sealed record CaptureSessionTitles(Guid UserId, MixEnum Mix, Guid? SessionId,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange> Changes, IReadOnlyList<string>? TitlesFound = null)
        : IRequest<SessionTitlesResult>;

    public sealed record SessionTitlesResult(
        IReadOnlyList<PlayerMilestoneRecord> Milestones, IReadOnlyList<TitleProgressDelta> Progress);

    private readonly IChartRepository _charts;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IScoreReader _phoenixScores;
    private readonly ITitleRepository _titles;
    private readonly IPlayerMilestoneRepository _milestones;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IBus _bus;

    public sealed record ProcessTitles(Guid UserId, MixEnum Mix = MixEnum.Phoenix) : IRequest;

    public TitleSaga(ICurrentUserAccessor currentUser,
        IScoreReader phoenixScores,
        IChartRepository charts,
        ITitleRepository titles,
        IPlayerMilestoneRepository milestones,
        IDateTimeOffsetAccessor dateTime,
        IBus bus)
    {
        _currentUser = currentUser;
        _phoenixScores = phoenixScores;
        _charts = charts;
        _titles = titles;
        _milestones = milestones;
        _dateTime = dateTime;
        _bus = bus;
    }

    public async Task<IEnumerable<TitleProgress>> Handle(GetTitleProgressQuery request,
        CancellationToken cancellationToken)
    {
        switch (request.Mix)
        {
            case MixEnum.XX:
            {
                IEnumerable<BestXXChartAttempt> attempts;
                if (_currentUser.IsLoggedIn)
                {
                    var userId = _currentUser.User.Id;
                    attempts = await _phoenixScores.GetBestXXAttempts(userId, cancellationToken);
                }
                else
                {
                    attempts = Array.Empty<BestXXChartAttempt>();
                }

                return XXTitleList.BuildProgress(attempts);
            }
            default:
            {
                if (TitleLists.For(request.Mix) is not { } list) return Array.Empty<TitleProgress>();

                ISet<Name> completedTitles;
                IEnumerable<RecordedPhoenixScore> scores;
                if (_currentUser.IsLoggedIn)
                {
                    var userId = _currentUser.User.Id;
                    completedTitles = (await _titles.GetCompletedTitles(request.Mix, userId, cancellationToken))
                        .Select(t => t.Title)
                        .ToHashSet();
                    scores = await _phoenixScores.GetBestScoresWithGhosts(request.Mix, userId, cancellationToken);
                }
                else
                {
                    scores = Array.Empty<RecordedPhoenixScore>();
                    completedTitles = new HashSet<Name>();
                }

                var charts = (await _charts.GetChartsWithGhosts(request.Mix, cancellationToken: cancellationToken))
                    .ToDictionary(c => c.Id);

                return list.BuildProgress(charts, scores, completedTitles);
            }
        }
    }

    private async Task<IEnumerable<TitleProgress>> GetProgress(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var scores = await _phoenixScores.GetBestScoresWithGhosts(mix, userId, cancellationToken);
        var completed = (await _titles.GetCompletedTitles(mix, userId, cancellationToken)).Select(t => t.Title)
            .ToHashSet();
        var charts = (await _charts.GetChartsWithGhosts(mix, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);

        return ListFor(mix).BuildProgress(charts, scores, completed);
    }

    private static IPhoenixTitleList ListFor(MixEnum mix)
    {
        return TitleLists.For(mix) ?? throw new ArgumentOutOfRangeException(nameof(mix), mix,
            "Title persistence only exists for a mix with a title list");
    }

    public async Task Consume(ConsumeContext<TitlesDetectedEvent> context)
    {
        var e = context.Message;
        var minted = await ProcessCharts(e.Mix, e.UserId, SiteTitles(e.TitlesFound), context.CancellationToken,
            sessionId: e.SessionId, announceLegacy: false, siteOnlyAnnounce: true);
        if (minted.Count == 0) return;

        await _bus.Publish(
            new NewTitlesAcquiredEvent(e.UserId,
                minted.Where(m => m.Kind == MilestoneKind.TitleCompleted).Select(m => m.Title!).ToArray(),
                new Dictionary<string, string>(), e.Mix, e.SessionId),
            context.CancellationToken);
    }

    private static IEnumerable<Name> SiteTitles(IEnumerable<string>? titles)
    {
        foreach (var title in titles ?? Array.Empty<string>())
            if (Name.TryParse(title, out var name))
                yield return name;
    }

    private ParagonLevel GetLevel(TitleProgress tp)
    {
        return tp is PhoenixTitleProgress pt ? pt.ParagonLevel : ParagonLevel.None;
    }

    private async Task<IReadOnlyList<PlayerMilestoneRecord>> ProcessCharts(MixEnum mix, Guid userId,
        IEnumerable<Name> newCharts, CancellationToken cancellationToken, Guid? sessionId = null,
        bool announceLegacy = true, bool mint = true, bool siteOnlyAnnounce = false)
    {
        var existingTitles = (await _titles.GetCompletedTitles(mix, userId, cancellationToken))
            .ToDictionary(t => t.Title);
        var titleProgress = (await GetProgress(mix, userId, cancellationToken)).ToArray();
        var newTitlesHash = newCharts.Distinct().ToHashSet();
        foreach (var title in titleProgress)
            if (newTitlesHash.Contains(title.Title.Name))
                title.Complete();

        var allCompleted = titleProgress.Where(t => t.IsComplete)
            .Select(t => new TitleAchievedRecord(userId, t.Title.Name, GetLevel(t))).ToArray();

        await _titles.SaveTitles(mix, userId, allCompleted, cancellationToken);

        if (allCompleted.Length != existingTitles.Count ||
            allCompleted.Any(c => !existingTitles.ContainsKey(c.Title)))
            await _bus.Publish(new PlayerTitlesChangedEvent(userId, mix), cancellationToken);

        var highest = allCompleted.Select(t => GetTitleByName(mix, t.Title))
            .Where(t => t is PhoenixDifficultyTitle).Cast<PhoenixDifficultyTitle>()
            .OrderByDescending(d => (int)d.Level)
            .ThenByDescending(d => d.RequiredRating)
            .FirstOrDefault();
        if (highest != null)
            await _titles.SetHighestDifficultyTitle(mix, userId, highest.Name, highest.Level, cancellationToken);

        if (!mint) return Array.Empty<PlayerMilestoneRecord>();

        var newCompleted = allCompleted.Where(c => !existingTitles.ContainsKey(c.Title))
            .Select(c => c.Title.ToString()).ToArray();
        var upgraded = allCompleted.Where(c =>
            existingTitles.ContainsKey(c.Title) && existingTitles[c.Title].ParagonLevel != c.ParagonLevel).ToArray();

        if (siteOnlyAnnounce)
        {
            newCompleted = newCompleted.Where(n => GetTitleByName(mix, Name.From(n)).CompletionRequired == 0)
                .ToArray();
            upgraded = upgraded.Where(u => GetTitleByName(mix, u.Title).CompletionRequired == 0).ToArray();
        }

        if (newCompleted.Length == 0 && upgraded.Length == 0) return Array.Empty<PlayerMilestoneRecord>();

        var writes = newCompleted
            .Select(t => new PlayerMilestoneWrite(MilestoneKind.TitleCompleted, sessionId, _dateTime.Now,
                Title: t))
            .ToArray();
        if (writes.Length > 0) await _milestones.Append(mix, userId, writes, cancellationToken);
        if (announceLegacy)
            await _bus.Publish(
                new NewTitlesAcquiredEvent(userId, newCompleted,
                    upgraded.ToDictionary(t => t.Title.ToString(), t => t.ParagonLevel.ToString()),
                    mix, sessionId),
                cancellationToken);
        return writes
            .Select(w => new PlayerMilestoneRecord(w.Kind, w.SessionId, w.OccurredAt, w.OldValue, w.NewValue,
                w.Title, w.Detail))
            .ToArray();
    }

    private static PhoenixTitle GetTitleByName(MixEnum mix, Name title)
    {
        return ListFor(mix).GetTitleByName(title);
    }

    public async Task<SessionTitlesResult> Handle(CaptureSessionTitles request,
        CancellationToken cancellationToken)
    {
        if (TitleLists.For(request.Mix) == null)
            return new SessionTitlesResult(Array.Empty<PlayerMilestoneRecord>(), Array.Empty<TitleProgressDelta>());

        var awarded = request.Mix.HasOfficialSite()
            ? null
            : (await _titles.GetCompletedTitles(request.Mix, request.UserId, cancellationToken))
            .Select(t => t.Title).ToHashSet();

        var siteTitles = SiteTitles(request.TitlesFound).ToArray();
        var badges = await ProcessCharts(request.Mix, request.UserId, siteTitles, cancellationToken,
            request.SessionId, announceLegacy: false, mint: siteTitles.Length > 0, siteOnlyAnnounce: true);

        var crossings = await ComputeBatchCompletions(request, awarded, cancellationToken);

        var progress = await ComputeProgressDeltas(request, cancellationToken);
        await PersistProgress(request, progress, cancellationToken);
        return new SessionTitlesResult(
            crossings.Concat(badges.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)).ToArray(), progress);
    }

    private async Task<IReadOnlyList<TitleProgressDelta>> ComputeProgressDeltas(CaptureSessionTitles request,
        CancellationToken cancellationToken)
    {
        var charts = (await _charts.GetChartsWithGhosts(request.Mix, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var completed = (await _titles.GetCompletedTitles(request.Mix, request.UserId, cancellationToken))
            .Select(t => t.Title).ToHashSet();
        var current = (await _phoenixScores.GetBestScoresWithGhosts(request.Mix, request.UserId, cancellationToken))
            .ToArray();
        var before = BeforeScores(current, request.Changes);

        var beforeByTitle = BuildProgress(request.Mix, charts, before, completed)
            .ToDictionary(t => t.Title.Name);
        return BuildProgress(request.Mix, charts, current, completed)
            .Where(t => !t.IsComplete && t.Title.CompletionRequired > 0 && t.Title is not ISpecificChartTitle)
            .Select(t => new TitleProgressDelta(t.Title.Name,
                beforeByTitle.TryGetValue(t.Title.Name, out var b) ? b.PercentComplete : 0,
                t.PercentComplete, ScopeOf(t), t.CompletionCount, t.Title.CompletionRequired))
            .Where(d => (int)(d.NewPercent * 100) > (int)(d.OldPercent * 100))
            .OrderByDescending(d => d.NewPercent)
            .Take(5)
            .ToArray();
    }

    private static string ScopeOf(TitleProgress progress)
    {
        return (progress as PhoenixTitleProgress)?.PhoenixTitle switch
        {
            Phoenix2PumbilityTitle pumbility => pumbility.Pool.ToString(),
            PhoenixDifficultyTitle difficulty => ((int)difficulty.Level).ToString(),
            _ => string.Empty
        };
    }

    private async Task PersistProgress(CaptureSessionTitles request, IReadOnlyList<TitleProgressDelta> deltas,
        CancellationToken cancellationToken)
    {
        var writes = deltas
            .Where(d => d.Scope.Length > 0)
            .Select(d => new PlayerMilestoneWrite(MilestoneKind.TitleProgress, request.SessionId, _dateTime.Now,
                d.OldPercent, d.NewPercent, d.Title,
                $"{d.Scope}|{(int)d.Current}|{(int)d.Required}"))
            .ToArray();
        if (writes.Length == 0) return;
        await _milestones.Append(request.Mix, request.UserId, writes, cancellationToken);
    }

    private static RecordedPhoenixScore[] BeforeScores(IReadOnlyList<RecordedPhoenixScore> current,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange> changes)
    {
        var changed = changes.GroupBy(c => c.ChartId).ToDictionary(g => g.Key, g => g.First());
        return current
            .Where(s => !changed.TryGetValue(s.ChartId, out var c) || c.OldScore != null)
            .Select(s => changed.TryGetValue(s.ChartId, out var c)
                ? s with { Score = PhoenixScore.From(c.OldScore!.Value), IsBroken = c.IsNewPass }
                : s)
            .ToArray();
    }

    private async Task<IReadOnlyList<PlayerMilestoneRecord>> ComputeBatchCompletions(CaptureSessionTitles request,
        IReadOnlySet<Name>? awarded, CancellationToken cancellationToken)
    {
        var charts = (await _charts.GetChartsWithGhosts(request.Mix, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var current = (await _phoenixScores.GetBestScoresWithGhosts(request.Mix, request.UserId, cancellationToken))
            .ToArray();
        var before = BeforeScores(current, request.Changes);

        var empty = (ISet<Name>)new HashSet<Name>();
        var beforeByTitle = BuildProgress(request.Mix, charts, before, empty).ToDictionary(t => t.Title.Name);

        var announced = new List<TitleProgress>();
        foreach (var title in BuildProgress(request.Mix, charts, current, empty)
                     .Where(t => t.Title.CompletionRequired > 0 && t.IsComplete)
                     .OrderBy(LadderOrder)
                     .ThenBy(t => t.Title.CompletionRequired)
                     .ThenBy(t => t.Title.Name.ToString(), StringComparer.OrdinalIgnoreCase))
        {
            var wasBefore = beforeByTitle.GetValueOrDefault(title.Title.Name);
            var newlyComplete = wasBefore is not { IsComplete: true };
            var neverAwarded = awarded != null && !awarded.Contains(title.Title.Name);
            if (newlyComplete || neverAwarded) announced.Add(title);
        }

        if (awarded is { Count: 0 })
            announced = announced.GroupBy(LadderOf).Select(rungs => rungs.MaxBy(t => t.Title.CompletionRequired)!)
                .ToList();

        var writes = announced.Select(title => new PlayerMilestoneWrite(MilestoneKind.TitleCompleted,
            request.SessionId, _dateTime.Now, Title: title.Title.Name.ToString())).ToList();

        if (writes.Count == 0) return Array.Empty<PlayerMilestoneRecord>();
        await _milestones.Append(request.Mix, request.UserId, writes, cancellationToken);
        return writes.Select(w => new PlayerMilestoneRecord(w.Kind, w.SessionId, w.OccurredAt, w.OldValue,
            w.NewValue, w.Title, w.Detail)).ToList();
    }

    private static int LadderOrder(TitleProgress progress)
    {
        return (progress as PhoenixTitleProgress)?.PhoenixTitle switch
        {
            Phoenix2PumbilityTitle { Pool: PumbilityPool.Total } => 0,
            Phoenix2PumbilityTitle { Pool: PumbilityPool.Singles } => 1,
            Phoenix2PumbilityTitle { Pool: PumbilityPool.Doubles } => 2,
            PhoenixDifficultyTitle => 3,
            PhoenixSkillTitle => 4,
            _ => 5
        };
    }

    private static object LadderOf(TitleProgress progress)
    {
        return (progress as PhoenixTitleProgress)?.PhoenixTitle is Phoenix2PumbilityTitle pumbility
            ? pumbility.Pool
            : progress.Title.Name;
    }

    private static IEnumerable<TitleProgress> BuildProgress(MixEnum mix, IDictionary<Guid, Chart> charts,
        IEnumerable<RecordedPhoenixScore> scores, ISet<Name> completed)
    {
        return ListFor(mix).BuildProgress(charts, scores, completed);
    }

    public async Task Handle(ProcessTitles request, CancellationToken cancellationToken)
    {
        await ProcessCharts(request.Mix, request.UserId, Array.Empty<Name>(), cancellationToken);
    }
}