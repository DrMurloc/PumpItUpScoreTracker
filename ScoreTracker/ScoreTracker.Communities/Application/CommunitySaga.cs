using MassTransit;
using MediatR;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Communities.Application;

internal sealed class CommunitySaga : IRequestHandler<CreateCommunityCommand>, IRequestHandler<JoinCommunityCommand>,
    IRequestHandler<LeaveCommunityCommand>,
    IRequestHandler<GetCommunityMembersQuery, IEnumerable<Guid>>,
    IRequestHandler<GetCommunityMembersForViewerQuery, IReadOnlySet<Guid>?>,
    IRequestHandler<GetCommunityLeaderboardQuery, IEnumerable<CommunityLeaderboardRecord>>,
    IRequestHandler<GetCommunityCompetitiveRangesQuery, IEnumerable<Contracts.CommunityCompetitiveRangeRecord>>,
    IRequestHandler<CreateInviteLinkCommand, Guid>,
    IRequestHandler<RevokeInviteLinkCommand>,
    IRequestHandler<GetMyCommunitiesQuery, IEnumerable<CommunityOverviewRecord>>,
    IRequestHandler<GetPublicCommunitiesQuery, IEnumerable<CommunityOverviewRecord>>,
    IRequestHandler<GetCommunityCountQuery, int>,
    IRequestHandler<DoesCommunityExistQuery, bool>,
    IRequestHandler<GetCommunityQuery, Community>,
    IRequestHandler<JoinCommunityByInviteCodeCommand>,
    IRequestHandler<GetCommunityInvitePreviewQuery, Contracts.CommunityInvitePreviewRecord?>,
    IRequestHandler<AddDiscordChannelToCommunityCommand>,
    IRequestHandler<RemoveDiscordChannelFromCommunityCommand>,
    IRequestHandler<GetPhoenixRecordsForCommunityQuery, IEnumerable<UserPhoenixScore>>,
    IConsumer<ScoreHighlightsCapturedEvent>,
    IConsumer<NewTitlesAcquiredEvent>

{
    private readonly IBotClient _bot;
    private readonly IBus _bus;
    private readonly IChartRepository _charts;
    private readonly ICommunityRepository _communities;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly CommunityFinder _finder;
    private readonly IMediator _mediator;
    private readonly IScoreReader _scores;
    private readonly IUserReader _users;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILocalizedTextAccessor _localizer;

    public CommunitySaga(ICurrentUserAccessor currentUser, ICommunityRepository communities, IBotClient bot,
        IUserReader users, IChartRepository charts, IScoreReader scores, IMediator mediator,
        IPlayerStatsReader playerStats, IDateTimeOffsetAccessor dateTime, ILocalizedTextAccessor localizer,
        IBus bus, CommunityFinder finder)
    {
        _bus = bus;
        _finder = finder;
        _currentUser = currentUser;
        _communities = communities;
        _bot = bot;
        _users = users;
        _charts = charts;
        _scores = scores;
        _mediator = mediator;
        _playerStats = playerStats;
        _dateTime = dateTime;
        _localizer = localizer;
    }

    public async Task Consume(ConsumeContext<NewTitlesAcquiredEvent> context)
    {
        var e = context.Message;
        var user = await _users.GetUser(e.UserId, context.CancellationToken);
        if (user == null) return;
        var titles = e.NewTitles.ToArray();
        await SendRichToCommunityDiscords(user,
            culture => BuildTitlesCards(user, e.Mix, titles, e.ParagonUpgrades, culture),
            context.CancellationToken);
    }

    private IReadOnlyList<RichBotMessage> BuildTitlesCards(User user, MixEnum mix,
        IReadOnlyList<string> newTitles, IDictionary<string, string> paragonUpgrades, string? culture)
    {
        var lines = new List<string>();
        lines.AddRange(newTitles.OrderBy(t => t)
            .Select(t => "🏅 " + _localizer.Get(culture, "**{0}** completed", Bracket(t))));
        lines.AddRange(paragonUpgrades.OrderBy(p => p.Key)
            .Select(p => "🏅 " + _localizer.Get(culture, "**{0}** paragon → {1}",
                Bracket(p.Key), ParagonEmoji(p.Value))));
        if (lines.Count == 0) return Array.Empty<RichBotMessage>();

        var earned = TitlesEarnedText(newTitles.Count, paragonUpgrades.Count, culture);
        var links = user.IsPublic
            ? new[]
            {
                new RichBotLink(_localizer.Get(culture, "See more"),
                    new Uri($"{SiteBase}/Player/{user.Id}/Sessions"))
            }
            : Array.Empty<RichBotLink>();

        return lines.Chunk(TitleCardLineCap)
            .Select(chunk => new RichBotMessage(
                new RichBotSection($"### {MixPrefix(mix)}**{user.Name}** — {earned}", user.ProfileImage),
                new IRichBotBlock[] { new RichBotDivider(), new RichBotText(string.Join("\n", chunk)) },
                $"#MIX|{mix}# {mix.GetName()} · PIU Scores",
                mix.GetAccentColor(), links))
            .ToArray();
    }

    private string TitlesEarnedText(int titles, int paragons, string? culture)
    {
        var parts = new List<string>();
        if (titles > 0)
            parts.Add(titles == 1
                ? _localizer.Get(culture, "1 title")
                : _localizer.Get(culture, "{0} titles", titles));
        if (paragons > 0)
            parts.Add(paragons == 1
                ? _localizer.Get(culture, "1 paragon")
                : _localizer.Get(culture, "{0} paragons", paragons));
        return string.Join(" · ", parts);
    }

    private const int ArtRowCap = 5;
    private const int NotableRowCap = 10;
    private const int MoreScoresCap = 10;
    private const int CoOpScoresCap = 5;
    private const int WeeklyLineCap = 4;
    private const int ProgressDeltaCap = 3;
    private const int FolderLineCap = 6;
    private const int TitleCardLineCap = 20;
    private const int BigGainThreshold = 10000;
    private const string SiteBase = "https://piuscores.arroweclip.se";

    private const int TokenWidth = 30;
    private const int CardCharBudget = 3600;
    private const int FooterReserve = 90;
    private static readonly string[] EmojiTokenPrefixes =
        { "#DIFFICULTY|", "#LETTERGRADE|", "#PLATE|", "#MIX|" };

    public async Task Consume(ConsumeContext<ScoreHighlightsCapturedEvent> context)
    {
        var e = context.Message;
        if (!e.Announce) return;
        var user = await _users.GetUser(e.UserId, context.CancellationToken);
        if (user == null) return;

        if (HardmodeVisibility.Carries(e) &&
            !await HardmodeOptIn.Read(_mediator, e.UserId, context.CancellationToken))
            e = HardmodeVisibility.Strip(e);

        var bests = (await _scores.GetBestScoresWithGhosts(e.Mix, e.UserId, context.CancellationToken))
            .Where(s => s.Score != null)
            .ToDictionary(s => s.ChartId);
        var charts = (await _charts.GetCharts(e.Mix,
                chartIds: e.Changes.Select(c => c.ChartId).Distinct(),
                cancellationToken: context.CancellationToken))
            .ToDictionary(c => c.Id);
        var scoringLevels = await _mediator.Send(new GetChartScoringLevelsQuery(e.Mix), context.CancellationToken);

        var known = e.Changes
            .Where(c => charts.ContainsKey(c.ChartId) && bests.ContainsKey(c.ChartId))
            .ToArray();
        if (known.Length == 0) return;

        var bigGain = known
            .Where(c => !charts[c.ChartId].IsGhost && !c.IsBroken && c.OldScore != null && c.NewScore != null &&
                        c.NewScore.Value - c.OldScore.Value >= BigGainThreshold)
            .OrderByDescending(c => c.NewScore!.Value - c.OldScore!.Value)
            .FirstOrDefault();

        bool Notable(ScoreHighlightsCapturedEvent.HighlightedChange c)
        {
            return c.Flags != HighlightFlags.None || ReferenceEquals(c, bigGain);
        }

        var promotable = known
            .OrderByDescending(Notable)
            .ThenBy(c => charts[c.ChartId].Type == ChartType.CoOp)
            .ThenByDescending(c => (int)charts[c.ChartId].Level)
            .ThenByDescending(c => scoringLevels.TryGetValue(c.ChartId, out var sl) ? sl : 0)
            .ThenByDescending(c => (int)(bests[c.ChartId].Score ?? 0))
            .ToArray();
        var notable = promotable.Where(Notable).Take(NotableRowCap).ToArray();
        if (notable.Length < ArtRowCap)
            notable = notable
                .Concat(promotable.Where(c => !Notable(c)).Take(ArtRowCap - notable.Length))
                .ToArray();
        var notableIds = notable.Select(c => c.ChartId).ToHashSet();
        var moreScores = known
            .Where(c => charts[c.ChartId].Type != ChartType.CoOp && !notableIds.Contains(c.ChartId))
            .OrderByDescending(c => (int)charts[c.ChartId].Level)
            .ThenByDescending(c => scoringLevels.TryGetValue(c.ChartId, out var sl) ? sl : 0)
            .ThenByDescending(c => (int)(bests[c.ChartId].Score ?? 0))
            .Take(MoreScoresCap)
            .ToArray();

        var coOpChanges = known
            .Where(c => charts[c.ChartId].Type == ChartType.CoOp && !notableIds.Contains(c.ChartId))
            .ToArray();
        var coOpScores = Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>();
        if (coOpChanges.Length > 0)
        {
            var coOpRatings = (await _mediator.Send(new GetCoOpRatingsQuery(), context.CancellationToken))
                .ToDictionary(r => r.ChartId, r => r.Ratings.Count > 0 ? r.Ratings.Values.Max(l => (int)l) : 0);
            coOpScores = coOpChanges
                .OrderByDescending(c => coOpRatings.GetValueOrDefault(c.ChartId, 0))
                .ThenByDescending(c => (int)(bests[c.ChartId].Score ?? 0))
                .Take(CoOpScoresCap)
                .ToArray();
        }

        var weekly = Array.Empty<WeeklyPlacementRecord>();
        try
        {
            var stats = await _playerStats.GetStats(e.Mix, e.UserId, context.CancellationToken);
            weekly = (await _mediator.Send(new GetUserWeeklyPlacementsQuery(e.UserId, e.Mix,
                    known.Select(c => c.ChartId).Distinct().ToArray()), context.CancellationToken))
                .Where(w => (int)charts[w.ChartId].Level >= CompetitiveFor(e.Mix, charts[w.ChartId].Type, stats) - 5)
                .OrderByDescending(w => (int)charts[w.ChartId].Level)
                .Take(WeeklyLineCap)
                .ToArray();
        }
        catch
        {
        }

        DailyStepPlacement? daily = null;
        var dailyChartId = Guid.Empty;
        try
        {
            var board = await _mediator.Send(new GetDailyStepQuery(e.Mix), context.CancellationToken);
            if (board != null && known.Any(c => c.ChartId == board.ChartId))
            {
                dailyChartId = board.ChartId;
                daily = await _mediator.Send(new GetDailyStepPlacementQuery(e.UserId, e.Mix),
                    context.CancellationToken);
            }
        }
        catch
        {
        }

        var reclears = await CrossMixReclears(e, known, context.CancellationToken);

        var passCharts = known
            .Where(c => c.IsNewPass && !c.IsBroken)
            .Select(c => charts[c.ChartId])
            .Where(c => !c.IsGhost && c.Type.Category() != ChartTypeCategory.CoOp);
        var folderStats = await FolderProgress(e.Mix, e.UserId, passCharts, FolderLineCap,
            context.CancellationToken);

        var inputs = new SnapshotInputs(e, user, known, notable, moreScores, coOpScores, charts, bests, weekly,
            daily, dailyChartId, reclears, bigGain?.ChartId);
        await SendRichToCommunityDiscords(user,
            culture => new[] { BuildSnapshotCard(inputs, folderStats, culture) }, context.CancellationToken);
    }

    private async Task<IReadOnlySet<Guid>> CrossMixReclears(ScoreHighlightsCapturedEvent e,
        IReadOnlyList<ScoreHighlightsCapturedEvent.HighlightedChange> known, CancellationToken cancellationToken)
    {
        var candidates = known.Where(c => c.IsNewPass && !c.IsBroken).Select(c => c.ChartId).ToHashSet();
        if (candidates.Count == 0) return candidates;

        var clearedElsewhere = new HashSet<Guid>();
        var platform = MixProfiles.For(e.Mix).Platform;
        foreach (var otherMix in Enum.GetValues<MixEnum>())
        {
            if (otherMix == e.Mix || otherMix.UsesLegacyScoring() ||
                MixProfiles.For(otherMix).Platform != platform) continue;
            foreach (var score in await _scores.GetBestScores(otherMix, e.UserId, cancellationToken))
                if (!score.IsBroken) clearedElsewhere.Add(score.ChartId);
        }

        if (e.Mix != MixEnum.XX)
            foreach (var attempt in await _scores.GetBestXXAttempts(e.UserId, cancellationToken))
                if (attempt.BestAttempt is { IsBroken: false }) clearedElsewhere.Add(attempt.Chart.Id);

        candidates.IntersectWith(clearedElsewhere);
        return candidates;
    }

    private sealed record SnapshotInputs(
        ScoreHighlightsCapturedEvent E,
        User User,
        ScoreHighlightsCapturedEvent.HighlightedChange[] Known,
        ScoreHighlightsCapturedEvent.HighlightedChange[] Notable,
        ScoreHighlightsCapturedEvent.HighlightedChange[] MoreScores,
        ScoreHighlightsCapturedEvent.HighlightedChange[] CoOpScores,
        Dictionary<Guid, Chart> Charts,
        Dictionary<Guid, RecordedPhoenixScore> Bests,
        WeeklyPlacementRecord[] Weekly,
        DailyStepPlacement? Daily,
        Guid DailyChartId,
        IReadOnlySet<Guid> Reclears,
        Guid? BigGainChartId);

    private RichBotMessage BuildSnapshotCard(SnapshotInputs inputs, string folderStats, string? culture)
    {
        var header = HeaderSection(inputs, culture);
        var statLines = StatLines(inputs.E.Mix, inputs.E.Milestones, culture);
        var achievementLines = AchievementLines(inputs.E, inputs.Weekly, inputs.Charts, inputs.Daily,
            inputs.DailyChartId, culture);

        var remaining = CardCharBudget - FooterReserve
            - Estimate(header.Markdown)
            - EstimateLines(statLines)
            - EstimateLines(achievementLines)
            - (string.IsNullOrWhiteSpace(folderStats) ? 0 : Estimate(folderStats));

        var blocks = new List<IRichBotBlock> { new RichBotDivider() };

        AddSection(blocks, statLines);
        AddSection(blocks, achievementLines);
        var shown = new HashSet<Guid>();
        AddNotableRows(blocks, inputs, culture, ref remaining, shown);
        AddCompactBucket(blocks, inputs.MoreScores, inputs, _localizer.Get(culture, "More scores"),
            ref remaining, shown);
        AddCompactBucket(blocks, inputs.CoOpScores, inputs, _localizer.Get(culture, "Co-Op"),
            ref remaining, shown);
        AddOverflowLine(blocks, inputs, culture, shown);

        if (!string.IsNullOrWhiteSpace(folderStats))
        {
            blocks.Add(new RichBotDivider());
            blocks.Add(new RichBotText(folderStats));
        }

        var reclearNote = shown.Overlaps(inputs.Reclears)
            ? " · " + _localizer.Get(culture, "\\* = reclears")
            : string.Empty;
        return new RichBotMessage(header, blocks,
            $"#MIX|{inputs.E.Mix}# {inputs.E.Mix.GetName()} · PIU Scores{reclearNote}",
            inputs.E.Mix.GetAccentColor(), Links(inputs, culture));
    }

    private static int Estimate(string? markdown)
    {
        if (string.IsNullOrEmpty(markdown)) return 0;
        var tokens = 0;
        foreach (var prefix in EmojiTokenPrefixes)
        {
            var idx = markdown.IndexOf(prefix, StringComparison.Ordinal);
            while (idx >= 0)
            {
                tokens++;
                idx = markdown.IndexOf(prefix, idx + prefix.Length, StringComparison.Ordinal);
            }
        }

        return EmojiTokens.WithoutTheCharts(markdown).Length + tokens * TokenWidth;
    }

    private static int EstimateLines(List<string> lines)
    {
        return lines.Count == 0 ? 0 : Estimate(string.Join("\n", lines));
    }

    private static void AddSection(List<IRichBotBlock> blocks, List<string> lines)
    {
        if (lines.Count == 0) return;
        blocks.Add(new RichBotText(string.Join("\n", lines)));
        blocks.Add(new RichBotDivider());
    }

    private void AddNotableRows(List<IRichBotBlock> blocks, SnapshotInputs inputs, string? culture,
        ref int remaining, HashSet<Guid> shown)
    {
        var artLeft = ArtRowCap;
        foreach (var change in inputs.Notable)
        {
            var chart = inputs.Charts[change.ChartId];
            var text = RowText(change, chart, inputs.Bests[change.ChartId],
                change.ChartId == inputs.BigGainChartId, ReclearMark(inputs, change.ChartId), culture);
            var cost = Estimate(text);
            if (cost > remaining) break;
            remaining -= cost;
            shown.Add(change.ChartId);
            blocks.Add(artLeft-- > 0 ? new RichBotSection(text, chart.Song.ImagePath) : new RichBotText(text));
        }
    }

    private static void AddCompactBucket(List<IRichBotBlock> blocks,
        ScoreHighlightsCapturedEvent.HighlightedChange[] rows, SnapshotInputs inputs, string label,
        ref int remaining, HashSet<Guid> shown)
    {
        if (rows.Length == 0) return;
        var used = Estimate($"-# {label}");
        var lines = new List<string>();
        foreach (var c in rows)
        {
            var row = CompactRow(c, inputs.Charts[c.ChartId], inputs.Bests[c.ChartId],
                ReclearMark(inputs, c.ChartId));
            var cost = Estimate(row) + 1;
            if (used + cost > remaining) break;
            used += cost;
            lines.Add(row);
            shown.Add(c.ChartId);
        }

        if (lines.Count == 0) return;
        remaining -= used;
        blocks.Add(new RichBotText($"-# {label}\n" + string.Join("\n", lines)));
    }

    private static string CompactRow(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best, string reclearMark)
    {
        return $"{EmojiTokens.Difficulty(chart)} {chart.Song.Name}{reclearMark} — **{(int)best.Score!.Value:N0}**" +
               UpscoreDelta(change, chart, best) + " " + GradeAndAward(chart, best);
    }

    private static string GradeAndAward(Chart chart, RecordedPhoenixScore best)
    {
        return EmojiTokens.LetterGrade(chart.Mix, best.Score!.Value.LetterGradeFor(chart.Mix), best.IsBroken) +
               EmojiTokens.Plate(chart.Mix, best.Plate);
    }

    private static string UpscoreDelta(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best)
    {
        if (change.IsNewPass || change.OldScore == null) return string.Empty;
        var gain = $" (+{(int)best.Score!.Value - change.OldScore.Value:N0})";
        var oldLetter = PhoenixScore.From(change.OldScore.Value).LetterGradeFor(chart.Mix);
        return oldLetter == best.Score!.Value.LetterGradeFor(chart.Mix)
            ? gain
            : gain + $" {EmojiTokens.LetterGrade(chart.Mix, oldLetter, false)} →";
    }

    private void AddOverflowLine(List<IRichBotBlock> blocks, SnapshotInputs inputs, string? culture,
        HashSet<Guid> shown)
    {
        var rest = inputs.Known.Where(c => !shown.Contains(c.ChartId)).ToArray();
        if (rest.Length == 0) return;

        var parts = rest
            .Where(c => inputs.Charts[c.ChartId].Type != ChartType.CoOp)
            .GroupBy(c => inputs.Charts[c.ChartId].DifficultyString)
            .OrderByDescending(g => (int)inputs.Charts[g.First().ChartId].Level)
            .Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ×{g.Count()}")
            .ToList();
        var restCoOps = rest.Count(c => inputs.Charts[c.ChartId].Type == ChartType.CoOp);
        if (restCoOps > 0) parts.Add($"CO-OP ×{restCoOps}");
        blocks.Add(new RichBotText(_localizer.Get(culture, "+{0} more: {1}", rest.Length,
            string.Join(", ", parts))));
    }

    private RichBotSection HeaderSection(SnapshotInputs inputs, string? culture)
    {
        var span = LevelSpan(inputs.E.Mix, inputs.Known
            .Where(c => inputs.Charts[c.ChartId].Type != ChartType.CoOp)
            .Select(c => inputs.Charts[c.ChartId]).ToArray());
        if (inputs.Known.Any(c => inputs.Charts[c.ChartId].Type == ChartType.CoOp))
            span = span.Length > 0 ? $"{span} · CO-OP" : "CO-OP";
        var header =
            $"### {MixPrefix(inputs.E.Mix)}**{inputs.User.Name}** — {CountsText(inputs.Known, culture)}" +
            (span.Length > 0 ? $"\n-# {span}" : string.Empty);
        return new RichBotSection(header, inputs.User.ProfileImage);
    }

    private string CountsText(ScoreHighlightsCapturedEvent.HighlightedChange[] known, string? culture)
    {
        var passes = known.Count(c => c.IsNewPass && !c.IsBroken);
        var upscores = known.Count(c => !c.IsNewPass && !c.IsBroken);
        if (passes > 0 && upscores > 0)
            return _localizer.Get(culture, "passed {0:N0} · upscored {1:N0}", passes, upscores);
        if (passes > 0)
            return passes == 1
                ? _localizer.Get(culture, "passed 1 chart")
                : _localizer.Get(culture, "passed {0:N0} charts", passes);
        if (upscores > 0)
            return upscores == 1
                ? _localizer.Get(culture, "upscored 1 chart")
                : _localizer.Get(culture, "upscored {0:N0} charts", upscores);
        return known.Length == 1
            ? _localizer.Get(culture, "updated 1 chart")
            : _localizer.Get(culture, "updated {0:N0} charts", known.Length);
    }

    private RichBotLink[] Links(SnapshotInputs inputs, string? culture)
    {
        if (!inputs.User.IsPublic) return Array.Empty<RichBotLink>();
        var session = inputs.E.SessionId == null ? string.Empty : $"?session={inputs.E.SessionId}";
        return new[]
        {
            new RichBotLink(_localizer.Get(culture, "See more"),
                new Uri($"{SiteBase}/Player/{inputs.User.Id}/Sessions{session}"))
        };
    }

    private static string ReclearMark(SnapshotInputs inputs, Guid chartId)
    {
        return inputs.Reclears.Contains(chartId) ? "\\*" : string.Empty;
    }

    private string RowText(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best, bool bigGain, string reclearMark, string? culture)
    {
        return change.IsNewPass
            ? PassRow(change, chart, best, bigGain, reclearMark, culture)
            : UpscoreRow(change, chart, best, bigGain, culture);
    }

    private List<string> StatLines(MixEnum mix, IReadOnlyList<PlayerMilestoneRecord> milestones, string? culture)
    {
        var levelUp = PumbilityLevelChange.TryFrom(mix, milestones);
        var hardmodeLevelUp = HardmodeLadders.LevelChange(mix, milestones);

        var lines = new List<string>();
        foreach (var m in milestones)
            switch (m.Kind)
            {
                case MilestoneKind.PumbilityGain:
                    lines.Add("📈 " + _localizer.Get(culture, "**PUMBILITY** {0:N0} → **{1:N0}** (+{2:N0})",
                                  m.OldValue, m.NewValue, m.NewValue - m.OldValue)
                              + (levelUp == null ? string.Empty : $" · 🆙 **{levelUp.CrossingText()}**"));
                    break;
                case MilestoneKind.SinglesPumbilityGain:
                    lines.Add("📈 " + _localizer.Get(culture, "**PUMBILITY (S)** {0:N0} → **{1:N0}** (+{2:N0})",
                        m.OldValue, m.NewValue, m.NewValue - m.OldValue));
                    break;
                case MilestoneKind.HardmodePumbilityGain:
                    lines.Add("💀 " + _localizer.Get(culture, "**Hardmode** {0:N0} → **{1:N0}** (+{2:N0})",
                                  m.OldValue, m.NewValue, m.NewValue - m.OldValue)
                              + (hardmodeLevelUp == null
                                  ? string.Empty
                                  : $" · 🆙 **{hardmodeLevelUp.CrossingText()}**"));
                    break;
                case MilestoneKind.HardmodeSinglesPumbilityGain:
                    lines.Add("💀 " + _localizer.Get(culture, "**Hardmode (S)** {0:N0} → **{1:N0}** (+{2:N0})",
                        m.OldValue, m.NewValue, m.NewValue - m.OldValue));
                    break;
                case MilestoneKind.HardmodeDoublesPumbilityGain:
                    lines.Add("💀 " + _localizer.Get(culture, "**Hardmode (D)** {0:N0} → **{1:N0}** (+{2:N0})",
                        m.OldValue, m.NewValue, m.NewValue - m.OldValue));
                    break;
                case MilestoneKind.OfficialPumbilityRank:
                    lines.Add("🌐 " + (m.OldValue == null
                        ? _localizer.Get(culture, "**{0}** — now ~#{1:0}", m.Detail, m.NewValue)
                        : _localizer.Get(culture, "**{0}** ~#{1:0} → ~#{2:0}", m.Detail, m.OldValue,
                            m.NewValue)));
                    break;
                case MilestoneKind.DoublesPumbilityGain:
                    lines.Add("📈 " + _localizer.Get(culture, "**PUMBILITY (D)** {0:N0} → **{1:N0}** (+{2:N0})",
                        m.OldValue, m.NewValue, m.NewValue - m.OldValue));
                    break;
                case MilestoneKind.SinglesCompetitiveGain:
                    lines.Add("📈 " + _localizer.Get(culture, "**Singles competitive** {0:0.00} → **{1:0.00}**",
                        m.OldValue, m.NewValue));
                    break;
                case MilestoneKind.DoublesCompetitiveGain:
                    lines.Add("📈 " + _localizer.Get(culture, "**Doubles competitive** {0:0.00} → **{1:0.00}**",
                        m.OldValue, m.NewValue));
                    break;
            }

        return lines;
    }

    private List<string> AchievementLines(ScoreHighlightsCapturedEvent e,
        WeeklyPlacementRecord[] weekly, Dictionary<Guid, Chart> charts,
        DailyStepPlacement? daily, Guid dailyChartId, string? culture)
    {
        var lines = new List<string>();
        var titles = e.Milestones.Where(m => m.Kind == MilestoneKind.TitleCompleted).ToArray();
        lines.AddRange(titles.Select(t =>
            "🏅 " + _localizer.Get(culture, "**{0}** completed", Bracket(t.Title))));
        lines.AddRange(HardmodeLadders.RungsCrossed(e.Mix, e.Milestones).Select(r =>
            "💀 " + _localizer.Get(culture, "**{0}** reached on Hardmode", Bracket(r.Title))));

        foreach (var moved in e.Milestones.Where(m => m.Kind == MilestoneKind.FolderProgress))
            lines.Add(FolderProgressLine(moved, culture));

        foreach (var lamp in e.Milestones.Where(m => m.Kind is MilestoneKind.FolderPassLamp
                     or MilestoneKind.FolderGradeLamp or MilestoneKind.FolderPlateLamp))
            lines.Add(LampLine(e.Mix, lamp, culture));

        lines.AddRange(weekly.Select(w =>
            "🏆 " + _localizer.Get(culture, "**#{0}** on {1} {2} weekly",
                w.Place, charts[w.ChartId].Song.Name,
                EmojiTokens.Difficulty(charts[w.ChartId]))));

        if (daily != null && charts.ContainsKey(dailyChartId))
            lines.Add("🏆 " + _localizer.Get(culture,
                daily.IsLimbo ? "**#{0}** on {1} {2} Daily Step (Limbo)" : "**#{0}** on {1} {2} Daily Step",
                daily.Place, charts[dailyChartId].Song.Name,
                EmojiTokens.Difficulty(charts[dailyChartId])));

        lines.AddRange(e.TitleProgress.Take(ProgressDeltaCap).Select(d =>
            "🏅 " + _localizer.Get(culture, "{0} {1}% → **{2}%**",
                Bracket(d.Title), (int)(d.OldPercent * 100), (int)(d.NewPercent * 100))));
        lines.AddRange(HardmodeTitleBars.From(e.Mix, e.Milestones)
            .Where(b => (int)(b.NewPercent * 100) > (int)(b.OldPercent * 100))
            .Select(b => "💀 " + _localizer.Get(culture, "Hardmode {0} {1}% → **{2}%**",
                Bracket(b.Title), (int)(b.OldPercent * 100), (int)(b.NewPercent * 100))));

        return lines;
    }

    private static string ParagonEmoji(string? detail)
    {
        return detail switch
        {
            null or "" or "None" => detail ?? string.Empty,
            "PG" => "#PLATE|PerfectGame#",
            _ => $"#LETTERGRADE|{detail}|False#"
        };
    }

    private string FolderProgressLine(PlayerMilestoneRecord m, string? culture)
    {
        var detail = FolderProgressDetail.TryParse(m.Detail);
        if (detail == null) return $"📈 {m.Detail}";

        var body = detail.GradeText == null
            ? $"**{detail.CompletionText}**"
            : _localizer.Get(culture, "**{0}** at {1}", detail.CompletionText, detail.GradeText);
        var line = $"{(detail.IsLamp ? "🎉" : "📈")} #DIFFICULTY|{detail.Folder}# {body}";
        return detail.IsLamp ? line + " 🎉" : line;
    }

    private string LampLine(MixEnum mix, PlayerMilestoneRecord m, string? culture)
    {
        var detail = (m.Detail ?? string.Empty).Split('|');
        return m.Kind switch
        {
            MilestoneKind.FolderPassLamp =>
                $"🎉 #DIFFICULTY|{detail[0]}# {_localizer.Get(culture, "**All passed!**")}",
            MilestoneKind.FolderGradeLamp when detail.Length == 2 =>
                $"🏆 #DIFFICULTY|{detail[0]}# {_localizer.Get(culture, "**All {0} or better**", detail[1])}",
            MilestoneKind.FolderPlateLamp when detail.Length == 2 =>
                $"🏆 #DIFFICULTY|{detail[0]}# {_localizer.Get(culture, "**All {0} or better**", EmojiTokens.PlateNamed(mix, detail[1]))}",
            _ => $"🏆 {m.Detail}"
        };
    }

    private async Task<string> FolderProgress(MixEnum mix, Guid userId, IEnumerable<Chart> passCharts,
        int? topFolders, CancellationToken cancellationToken)
    {
        var groups = passCharts.GroupBy(c => (c.Type, c.Level))
            .OrderByDescending(g => g.Count()).ThenByDescending(g => (int)g.Key.Level)
            .ToArray();
        if (topFolders != null) groups = groups.Take(topFolders.Value).ToArray();
        var parts = new List<string>();
        foreach (var group in groups.OrderByDescending(g => (int)g.Key.Level).ThenBy(g => g.Key.Type))
        {
            var total = (await _mediator.Send(new GetChartsQuery(mix, group.Key.Level, group.Key.Type),
                cancellationToken)).Count();
            var clears = await _scores.GetClearCount(mix, userId, group.Key.Type, group.Key.Level,
                cancellationToken);
            if (total > 0)
                parts.Add($"{EmojiTokens.FolderOf(group.First())} {clears}/{total}");
        }

        return string.Join(" · ", parts);
    }

    private static string LevelSpan(MixEnum mix, IReadOnlyList<Chart> charts)
    {
        var parts = new List<string>();
        foreach (var type in new[] { ChartTypeCategory.Single.TypeOn(mix), ChartTypeCategory.Double.TypeOn(mix) })
        {
            var shortHand = type.GetShortHand();
            var levels = charts.Where(c => c.Type == type).Select(c => (int)c.Level).ToArray();
            if (!levels.Any()) continue;
            var min = levels.Min();
            var max = levels.Max();
            parts.Add(min == max ? $"{shortHand}{min}" : $"{shortHand}{min}–{shortHand}{max}");
        }

        return string.Join(" · ", parts);
    }

    private string PassRow(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best, bool bigGain, string reclearMark, string? culture)
    {
        return $"{EmojiTokens.Difficulty(chart)} {SongLink(change, chart, bigGain)}{reclearMark}\n" +
               $"**{(int)best.Score!.Value:N0}** " + GradeAndAward(chart, best) +
               FlagCaption(change, chart, best, bigGain, culture);
    }

    private string UpscoreRow(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best, bool bigGain, string? culture)
    {
        return $"{EmojiTokens.Difficulty(chart)} {SongLink(change, chart, bigGain)} " +
               $"**{(int)best.Score!.Value:N0}**" + UpscoreDelta(change, chart, best) +
               " " + GradeAndAward(chart, best) +
               FlagCaption(change, chart, best, bigGain, culture);
    }

    private static string SongLink(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        bool bigGain)
    {
        var link = $"[{chart.Song.Name}]({SiteBase}/Chart/{chart.Id})";
        return change.Flags == HighlightFlags.None && !bigGain ? link : $"**{link}**";
    }

    private string FlagCaption(ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart,
        RecordedPhoenixScore best, bool bigGain, string? culture)
    {
        var flags = change.Flags;
        if (flags == HighlightFlags.None && !bigGain) return string.Empty;
        var d = change.Detail;
        var parts = new List<string>();
        if (flags.HasFlag(HighlightFlags.PumbilityTop50))
            parts.Add("👑 " + (d?.PumbilityRank != null
                ? _localizer.Get(culture, "#{0} in your PUMBILITY", d.PumbilityRank)
                : _localizer.Get(culture, "PUMBILITY top 50")));
        if (flags.HasFlag(HighlightFlags.HardmodeTop50))
            parts.Add("💀 " + (d?.HardmodeRank != null
                ? _localizer.Get(culture, "#{0} in your Hardmode", d.HardmodeRank)
                : _localizer.Get(culture, "Hardmode fifty")));
        if (flags.HasFlag(HighlightFlags.ScoreQuality90)) parts.Add(PeerCaption(d, best, culture));
        if (flags.HasFlag(HighlightFlags.FolderDebut))
            parts.Add("🆕 " + (d?.FolderDebutOrdinal != null
                ? $"{Ordinal(d.FolderDebutOrdinal.Value, culture)} {chart.Type.GetShortHand()}{(int)chart.Level}"
                : _localizer.Get(culture, "Folder debut")));
        if (flags.HasFlag(HighlightFlags.FolderCompletion90))
            parts.Add("📁 " + _localizer.Get(culture, "Nearly complete folder"));
        if (flags.HasFlag(HighlightFlags.CompetitiveImprover))
            parts.Add("⬆ " + _localizer.Get(culture, "Raised competitive level"));
        if (flags.HasFlag(HighlightFlags.OfficialBoardPlacement) && d?.OfficialPlace != null)
            parts.Add("🌐 " + _localizer.Get(culture, "~#{0} on the official board", d.OfficialPlace));
        if (d?.AttemptsBeforeClear is > 0)
            parts.Add("🎯 " + _localizer.Get(culture, "Cleared on attempt {0}", d.AttemptsBeforeClear + 1));
        if (bigGain) parts.Add("💥 " + _localizer.Get(culture, "Biggest gain of the session"));
        return "\n-# " + string.Join(" · ", parts);
    }

    private string PeerCaption(HighlightDetail? d, RecordedPhoenixScore best, string? culture)
    {
        if (d?.PeerCount is null or 0) return "📊 " + _localizer.Get(culture, "Top scores among peers");
        var isPg = best.Score != null && (int)best.Score.Value == 1_000_000;
        if (isPg && d.PeerPgCount is > 1)
            return "📊 " + _localizer.Get(culture, "PG · {0} of {1} peers have it", d.PeerPgCount - 1,
                d.PeerCount - 1);
        return "📊 " + _localizer.Get(culture, "#{0} of {1} peers", (d.PeerBetterCount ?? 0) + 1, d.PeerCount);
    }

    private static string Bracket(string? title)
    {
        if (string.IsNullOrEmpty(title)) return string.Empty;
        return title.StartsWith('[') ? title : $"[{title}]";
    }

    private string Ordinal(int n, string? culture)
    {
        return n switch
        {
            1 => _localizer.Get(culture, "First"),
            2 => _localizer.Get(culture, "Second"),
            3 => _localizer.Get(culture, "Third"),
            _ => $"#{n}"
        };
    }

    private static string Abbrev(int score)
    {
        return $"{score / 1000}k";
    }

    private static double CompetitiveFor(MixEnum mix, ChartType type, PlayerStatsRecord stats)
    {
        if (type == ChartTypeCategory.Single.TypeOn(mix)) return stats.SinglesCompetitiveLevel;
        return type == ChartTypeCategory.Double.TypeOn(mix) ? stats.DoublesCompetitiveLevel : 0;
    }

    public async Task Handle(AddDiscordChannelToCommunityCommand request, CancellationToken cancellationToken)
    {
        var community = await LoadCommunity(request.CommunityName, request.InviteCode, cancellationToken);

        foreach (var existingChannel in community.Channels.Where(c => c.ChannelId == request.ChannelId).ToArray())
            community.Channels.Remove(existingChannel);

        var culture = SupportedCultures.NormalizeOrNull(request.Culture);
        community.Channels.Add(new Community.ChannelConfiguration(request.ChannelId, culture));
        await _communities.SaveCommunity(community, cancellationToken);

        await _bot.SendMessage(
            _localizer.Get(culture,
                "This channel was updated to receive notifications for the {0} community in PIU Scores!",
                (string)community.Name),
            request.ChannelId, cancellationToken);
    }

    public async Task Handle(CreateCommunityCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.User.Id;
        if (await _mediator.Send(new GetPendingAccountDeletionQuery(userId), cancellationToken) != null)
            throw new DeniedFromCommunityException(
                "Your account is scheduled for deletion, so you can't create a community.");

        if (await IsTaken(request.CommunityName, cancellationToken))
            throw new CommunityAlreadyExistsException(request.CommunityName);
        var community = new Community(request.CommunityName, userId, request.PrivacyType, false);
        community.MemberIds.Add(userId);
        await _communities.SaveCommunity(community,
            cancellationToken);
    }

    public async Task<Guid> Handle(CreateInviteLinkCommand request, CancellationToken cancellationToken)
    {
        var community = await GetCommunityToManageInvites(request.CommunityName, cancellationToken);

        var newCode = Guid.NewGuid();
        community.InviteCodes[newCode] = request.ExpirationDate;
        await _communities.SaveCommunity(community, cancellationToken);
        return newCode;
    }

    public async Task Handle(RevokeInviteLinkCommand request, CancellationToken cancellationToken)
    {
        var community = await GetCommunityToManageInvites(request.CommunityName, cancellationToken);

        if (community.InviteCodes.Remove(request.InviteCode))
            await _communities.SaveCommunity(community, cancellationToken);
    }

    private async Task<Community> GetCommunityToManageInvites(Name name, CancellationToken cancellationToken)
    {
        var community = await GetCommunity(name, cancellationToken);
        if (!community.HasPermission(_currentUser.User.Id, CommunityPermission.ManageInviteLinks))
            throw new DeniedFromCommunityException(
                "You must have the invite-links permission to manage invite links for this community");

        return community;
    }

    public async Task<IEnumerable<CommunityLeaderboardRecord>> Handle(GetCommunityLeaderboardQuery request,
        CancellationToken cancellationToken)
    {
        var community = await GetCommunity(request.Community, cancellationToken);
        if (community.PrivacyType == CommunityPrivacyType.Private && !(_currentUser.IsLoggedIn &&
                                                                       community.MemberIds.Contains(_currentUser
                                                                           .User.Id)))
            throw new DeniedFromCommunityException("This community is private and you must be a member to view it");

        var leaderboard = await _communities.GetLeaderboard(request.Mix, community.Name, cancellationToken);

        var viewerIsMember = _currentUser.IsLoggedIn && community.MemberIds.Contains(_currentUser.User.Id);
        return viewerIsMember ? leaderboard : leaderboard.Where(l => l.IsPublic).ToArray();
    }

    public async Task<IEnumerable<Contracts.CommunityCompetitiveRangeRecord>> Handle(
        GetCommunityCompetitiveRangesQuery request, CancellationToken cancellationToken)
    {
        return await _communities.GetCompetitiveRanges(request.Mix, cancellationToken);
    }

    public async Task<Community> Handle(GetCommunityQuery request, CancellationToken cancellationToken)
    {
        var community = await GetCommunity(request.CommunityName, cancellationToken);
        if (community.PrivacyType == CommunityPrivacyType.Private &&
            !(_currentUser.IsLoggedIn && community.MemberIds.Contains(_currentUser.User.Id)))
            throw new CommunityNotFoundException();

        return community;
    }

    public async Task<IEnumerable<CommunityOverviewRecord>> Handle(GetMyCommunitiesQuery request,
        CancellationToken cancellationToken)
    {
        return _finder.Shown(_currentUser.IsLoggedIn
            ? await _communities.GetCommunities(_currentUser.User.Id, cancellationToken)
            : await _communities.GetPublicCommunities(cancellationToken));
    }

    public async Task<IEnumerable<UserPhoenixScore>> Handle(GetPhoenixRecordsForCommunityQuery request,
        CancellationToken cancellationToken)
    {
        var community = await _finder.Find(request.CommuityName, cancellationToken);
        if (community == null) return Array.Empty<UserPhoenixScore>();

        var viewerIsMember = _currentUser.IsLoggedIn && community.MemberIds.Contains(_currentUser.User.Id);
        if (!viewerIsMember && community.PrivacyType == CommunityPrivacyType.Private)
            return Array.Empty<UserPhoenixScore>();

        var scores = await _scores.GetPhoenixScores(request.Mix, community.MemberIds, request.ChartId,
            cancellationToken);
        return viewerIsMember ? scores : scores.Where(score => score.IsPublic).ToArray();
    }

    public async Task<IEnumerable<CommunityOverviewRecord>> Handle(GetPublicCommunitiesQuery request,
        CancellationToken cancellationToken)
    {
        return _finder.Shown(await _communities.GetPublicCommunities(cancellationToken));
    }

    public async Task<int> Handle(GetCommunityCountQuery request, CancellationToken cancellationToken)
    {
        return await _communities.CountNonRegionalCommunities(cancellationToken);
    }

    public async Task<bool> Handle(DoesCommunityExistQuery request, CancellationToken cancellationToken)
    {
        return await IsTaken(request.CommunityName, cancellationToken);
    }

    private async Task<bool> IsTaken(Name name, CancellationToken cancellationToken)
    {
        return (_finder.IsLive && await _communities.IsNamedLikeAPlace(name, cancellationToken)) ||
               await _communities.GetCommunityByName(name, cancellationToken) != null;
    }

    public async Task<IEnumerable<Guid>> Handle(GetCommunityMembersQuery request,
        CancellationToken cancellationToken)
    {
        var community = await _finder.Find(request.CommunityName, cancellationToken);
        return community?.MemberIds ?? (IEnumerable<Guid>)Array.Empty<Guid>();
    }

    public async Task<IReadOnlySet<Guid>?> Handle(GetCommunityMembersForViewerQuery request,
        CancellationToken cancellationToken)
    {
        var community = await _finder.FindAsEverybody(request.CommunityName, cancellationToken);
        if (community is null) return null;

        if (community.PrivacyType == CommunityPrivacyType.Private
            && (request.ViewerUserId is null || !community.MemberIds.Contains(request.ViewerUserId.Value)))
            return null;

        return community.MemberIds.ToHashSet();
    }

    public async Task Handle(JoinCommunityByInviteCodeCommand request, CancellationToken cancellationToken)
    {
        var community = await _communities.GetCommunityByInviteCode(request.InviteCode, cancellationToken);
        if (community == null) throw new CommunityNotFoundException();
        await Handle(new JoinCommunityCommand(community.Value, request.InviteCode), cancellationToken);
    }

    public async Task<Contracts.CommunityInvitePreviewRecord?> Handle(GetCommunityInvitePreviewQuery request,
        CancellationToken cancellationToken)
    {
        var communityName = await _communities.GetCommunityByInviteCode(request.InviteCode, cancellationToken);
        if (communityName == null) return null;
        var community = await _finder.Find(communityName.Value, cancellationToken);
        if (community == null) return null;

        community.InviteCodes.TryGetValue(request.InviteCode, out var expiration);
        var today = new DateOnly(_dateTime.Now.Year, _dateTime.Now.Month, _dateTime.Now.Day);
        var userId = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        return new Contracts.CommunityInvitePreviewRecord(
            community.Name,
            community.PrivacyType,
            community.MemberIds.Count,
            expiration,
            expiration < today,
            userId != null && community.IsBanned(userId.Value),
            userId != null && community.MemberIds.Contains(userId.Value));
    }

    public async Task Handle(JoinCommunityCommand request, CancellationToken cancellationToken)
    {
        var userId = request.UserId ?? _currentUser.User.Id;
        var community = await GetCommunityFor(request.CommunityName, request.UserId, cancellationToken);

        if (community.IsBanned(userId))
            throw new DeniedFromCommunityException("You have been banned from this community");

        if (community.MemberIds.Contains(userId)) return;
        if (request.UserId is null) await RefuseWhatTheSiteDecides(community, userId, cancellationToken);

        switch (community.PrivacyType)
        {
            case CommunityPrivacyType.Public:
                break;
            case CommunityPrivacyType.Private:
            case CommunityPrivacyType.PublicWithCode:
                var code = request.InviteCode ??
                           throw new DeniedFromCommunityException("This community requires an invite code");
                if (!community.InviteCodes.ContainsKey(code))
                    throw new DeniedFromCommunityException(
                        "This is not a valid community code for this community.");

                if (community.InviteCodes.TryGetValue(code, out var expirationDate) && expirationDate <
                    new DateOnly(_dateTime.Now.Year, _dateTime.Now.Month, _dateTime.Now.Day))
                    throw new DeniedFromCommunityException("This invite code is expired");

                break;
            default:
                throw new DeniedFromCommunityException("Community privacy type could not be determined");
        }

        await _communities.AddMembership(community.Name, userId, cancellationToken);
        await SettleDiscordRoles(community.Name, userId, cancellationToken);
    }

    public async Task Handle(LeaveCommunityCommand request, CancellationToken cancellationToken)
    {
        var userId = request.UserId ?? _currentUser.User.Id;
        var community = await GetCommunityFor(request.CommunityName, request.UserId, cancellationToken);
        if (!community.MemberIds.Contains(userId)) return;
        if (request.UserId is null) await RefuseWhatTheSiteDecides(community, userId, cancellationToken);

        await _communities.RemoveMembership(community.Name, userId, cancellationToken);
        await SettleDiscordRoles(community.Name, userId, cancellationToken);
    }

    private async Task<Community> GetCommunityFor(Name name, Guid? putInByTheSite, CancellationToken cancellationToken)
    {
        if (putInByTheSite is null) return await GetCommunity(name, cancellationToken);
        return await _communities.GetCommunityByName(name, cancellationToken) ?? throw new CommunityNotFoundException();
    }

    private async Task RefuseWhatTheSiteDecides(Community community, Guid userId, CancellationToken cancellationToken)
    {
        if (!_finder.ShowsPlaces) return;
        if (community.Name == SystemCommunities.World || (community.Place is { } place &&
                                                          await _users.GetUser(userId, cancellationToken) is { } user &&
                                                          user.LivesIn(place)))
            throw new DeniedFromCommunityException("The site puts its players in this one, and takes them out");
    }

    private async Task SettleDiscordRoles(Name communityName, Guid userId, CancellationToken cancellationToken)
    {
        if (await _communities.GetCommunityId(communityName, cancellationToken) is { } communityId)
            await _bus.Publish(new ReconcileDiscordRolesCommand(communityId, userId), cancellationToken);
    }

    public async Task Handle(RemoveDiscordChannelFromCommunityCommand request, CancellationToken cancellationToken)
    {
        var community = await GetCommunity(request.CommunityName, cancellationToken);

        var culture = community.Channels
            .FirstOrDefault(c => c.ChannelId == request.ChannelId)?.Culture;
        foreach (var existingChannel in community.Channels.Where(c => c.ChannelId == request.ChannelId).ToArray())
            community.Channels.Remove(existingChannel);

        await _communities.SaveCommunity(community, cancellationToken);

        await _bot.SendMessage(
            _localizer.Get(culture,
                "This channel no longer receives notifications for the {0} community in PIU Scores",
                (string)community.Name),
            request.ChannelId, cancellationToken);
    }

    private async Task<Community> GetCommunity(Name name, CancellationToken cancellationToken)
    {
        var community = await _finder.Find(name, cancellationToken);
        return community ?? throw new CommunityNotFoundException();
    }

    private async Task<Community> LoadCommunity(Name? communityName, Guid? inviteCode,
        CancellationToken cancellationToken)
    {
        if (inviteCode != null)
            communityName = await _communities.GetCommunityByInviteCode(inviteCode.Value, cancellationToken) ??
                            throw new CommunityNotFoundException();

        if (communityName == null)
            throw new InvalidOperationException("Community Name must be provided if invite code is not used");

        var community = await GetCommunity(communityName.Value, cancellationToken);
        if (community.RequiresCode && (inviteCode == null || !community.InviteCodes.ContainsKey(inviteCode.Value) ||
                                       community.InviteCodes[inviteCode.Value] <
                                       new DateOnly(_dateTime.Now.Year, _dateTime.Now.Month,
                                           _dateTime.Now.Day)))
            throw new CommunityNotFoundException();

        return community;
    }

    private static string MixPrefix(MixEnum mix)
    {
        return mix == MixEnum.Phoenix ? string.Empty : "[" + mix.GetName() + "] ";
    }

    private async Task SendRichToCommunityDiscords(User user,
        Func<string?, IReadOnlyList<RichBotMessage>> render, CancellationToken cancellationToken)
    {
        var channels = await GetCommunityChannels(user, cancellationToken);
        if (!channels.Any()) return;
        foreach (var group in channels.GroupBy(c => c.Culture))
        {
            var messages = render(group.Key);
            if (!messages.Any()) continue;
            await _bot.SendRichMessages(messages, group.Select(c => c.ChannelId).ToArray(), cancellationToken);
        }
    }

    private async Task<IReadOnlyList<DiscordFeedChannel>> GetCommunityChannels(User user,
        CancellationToken cancellationToken)
    {
        var communities = _finder.Shown(await _communities.GetCommunities(user.Id, cancellationToken))
            .Where(community => user.IsPublic || !community.IsBigRegionOrState);
        var channels = new List<DiscordFeedChannel>();
        foreach (var communityName in communities.Select(c => c.CommunityName))
        {
            var community = await _communities.GetCommunityByName(communityName, cancellationToken);
            if (community == null) continue;

            channels.AddRange(community.Channels.Select(c =>
                new DiscordFeedChannel(c.ChannelId, c.Culture ?? community.DefaultLanguage)));
        }

        return channels.GroupBy(c => c.ChannelId).Select(g => g.First()).ToList();
    }
}