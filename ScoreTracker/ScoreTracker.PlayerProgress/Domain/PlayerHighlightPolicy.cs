using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Models.Titles.Rise;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.PlayerProgress.Domain;

internal static class PlayerHighlightPolicy
{
    public const double PgRarityThreshold = 0.01;

    public const int PgMinLevel = 20;

    public const int PumbilityTopRank = 10;

    public const int FolderFirstMaxOrdinal = 3;

    public const int FolderTierMinPercent = 60;

    public const PhoenixLetterGrade FolderGradeMin = PhoenixLetterGrade.S;

    public const double PeerEliteFraction = 0.05;

    public const int PeerEliteMinCohort = 10;

    public const int MaxWinsPerEvent = 4;

    private const string PerfectGamePlate = "Perfect Game";
    private const string DefaultTitleDescription = "Default title";

    private static readonly IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<string, Phoenix2PumbilityTitle>>
        PumbilityRungs = Enum.GetValues<MixEnum>().Where(m => m.UsesPhoenix2Pumbility())
            .ToDictionary(m => m, m => (IReadOnlyDictionary<string, Phoenix2PumbilityTitle>)PumbilityLadders.For(m)
                .ToDictionary(t => t.Name.ToString(), t => t, StringComparer.OrdinalIgnoreCase));

    private static readonly IReadOnlyDictionary<string, Phoenix2PumbilityTitle> NoPumbilityRungs =
        new Dictionary<string, Phoenix2PumbilityTitle>(StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlyDictionary<string, PhoenixTitle> SkillRungs = RiseTitleList.TrackTitles
        .ToDictionary(t => t.Name.ToString(), t => t, StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string> DefaultTitleNames = PhoenixTitleList.BuildList()
        .Concat(Phoenix2TitleList.BuildList())
        .Where(t => string.Equals(t.Description, DefaultTitleDescription, StringComparison.OrdinalIgnoreCase))
        .Select(t => t.Name.ToString())
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<SignificantWin> Classify(ScoreHighlightsCapturedEvent e,
        IReadOnlyDictionary<Guid, Chart> charts, RaritySnapshot snapshot, PlayerStatsRecord stats)
    {
        var wins = new List<(int Priority, SignificantWin Win)>();

        foreach (var milestone in e.Milestones)
        {
            var win = ClassifyMilestone(milestone);
            if (win is not null) wins.Add(win.Value);
        }

        wins.AddRange(ClassifyTitles(e.Mix, e.Milestones));

        if (PumbilityLevelChange.TryFrom(e.Mix, e.Milestones) is { } levelUp)
            wins.Add((PriorityPumbilityLevelUp, new SignificantWin(WinKind.PumbilityLevelUp,
                Rank: levelUp.To.Index, PoolValue: levelUp.NewPool)));

        wins.AddRange(ClassifyHardmode(e.Mix, e.Milestones));

        foreach (var change in e.Changes)
        {
            if (!charts.TryGetValue(change.ChartId, out var chart) || chart.IsGhost) continue;
            var win = ClassifyChange(change, chart, snapshot, stats);
            if (win is not null) wins.Add(win.Value);
        }

        return wins
            .OrderBy(w => w.Priority)
            .ThenBy(w => w.Win.RarityShare ?? 1.0)
            .ThenBy(w => w.Win.Rank ?? int.MaxValue)
            .Take(MaxWinsPerEvent)
            .Select(w => w.Win)
            .ToArray();
    }

    private static (int Priority, SignificantWin Win)? ClassifyMilestone(PlayerMilestoneRecord milestone)
    {
        if (milestone.Kind == MilestoneKind.FolderPassLamp && milestone.Detail is { Length: > 0 } folder)
            return (PriorityFolderComplete, new SignificantWin(WinKind.FolderComplete, Difficulty: folder));

        if (milestone.Kind == MilestoneKind.FolderProgress) return ClassifyFolderProgress(milestone);

        return null;
    }

    private static IEnumerable<(int Priority, SignificantWin Win)> ClassifyHardmode(MixEnum mix,
        IReadOnlyList<PlayerMilestoneRecord> milestones)
    {
        if (mix != MixEnum.Phoenix2) yield break;

        var moved = milestones.FirstOrDefault(m =>
            m is { Kind: MilestoneKind.HardmodePumbilityGain, OldValue: not null, NewValue: not null });
        if (moved == null) yield break;

        var parts = (moved.Detail ?? string.Empty).Split('|');
        if (parts.Length == 2 && int.TryParse(parts[0], out var place) && place <= PumbilityTopRank)
            yield return (PriorityTopPumbility, new SignificantWin(WinKind.HardmodeBoard,
                Rank: place, PoolValue: moved.NewValue));

        var crossed = HardmodeLadders.RungsCrossed(mix, milestones)
            .LastOrDefault(r => r.Pool == PumbilityPool.Total);
        if (crossed != null)
            yield return (PriorityTitle, new SignificantWin(WinKind.HardmodeTitle,
                TitleName: crossed.Title, PoolValue: moved.NewValue));
    }

    private static IEnumerable<(int Priority, SignificantWin Win)> ClassifyTitles(MixEnum mix,
        IReadOnlyList<PlayerMilestoneRecord> milestones)
    {
        var completed = milestones
            .Where(m => m.Kind == MilestoneKind.TitleCompleted && m.Title is { Length: > 0 })
            .Select(m => m.Title!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(t => !DefaultTitleNames.Contains(t))
            .ToArray();

        var rungs = PumbilityRungs.GetValueOrDefault(mix) ?? NoPumbilityRungs;

        foreach (var pool in completed.Where(rungs.ContainsKey).GroupBy(t => rungs[t].Pool))
            yield return Climb(pool.OrderBy(t => rungs[t].CompletionRequired).ToArray());

        foreach (var track in completed.Where(SkillRungs.ContainsKey).GroupBy(t => SkillRungs[t].Ladder))
            yield return Climb(track.OrderBy(t => SkillRungs[t].Rung).ToArray());

        foreach (var title in completed.Where(t => !rungs.ContainsKey(t) && !SkillRungs.ContainsKey(t)))
            yield return Climb(title);
    }

    private static (int Priority, SignificantWin Win) Climb(params string[] rungs)
    {
        return (PriorityTitle, rungs.Length == 1
            ? new SignificantWin(WinKind.BigTitle, TitleName: rungs[0])
            : new SignificantWin(WinKind.PumbilityTitleSpan, TitleName: rungs[^1], Detail: rungs[0]));
    }

    private static (int Priority, SignificantWin Win)? ClassifyFolderProgress(PlayerMilestoneRecord milestone)
    {
        var detail = FolderProgressDetail.TryParse(milestone.Detail);
        if (detail == null) return null;

        var deepTier = detail.TierMoved && detail.Tier >= FolderTierMinPercent;
        var topGrade = detail.GradeMoved && detail.Grade >= FolderGradeMin;
        if (!deepTier && !topGrade) return null;

        if (detail.IsLamp) return null;

        return (PriorityFolderProgress, new SignificantWin(WinKind.FolderProgress,
            Difficulty: detail.Folder, Rank: detail.Tier,
            Detail: deepTier ? null : detail.Grade?.GetName()));
    }

    private static (int Priority, SignificantWin Win)? ClassifyChange(
        ScoreHighlightsCapturedEvent.HighlightedChange change, Chart chart, RaritySnapshot snapshot,
        PlayerStatsRecord stats)
    {
        if (IsPerfectGame(change) && !change.IsBroken && (int)chart.Level >= PgMinLevel)
        {
            var share = PgShare(chart.Id, snapshot);
            return share < PgRarityThreshold
                ? (PriorityNotablePg, Win(WinKind.NotablePg, chart, change.NewScore, rarityShare: share))
                : null;
        }

        if (change.Flags.HasFlag(HighlightFlags.PumbilityTop50)
            && change.Detail?.PumbilityRank is { } rank && rank <= PumbilityTopRank)
            return (PriorityTopPumbility, Win(WinKind.TopPumbility, chart, change.NewScore, rank: rank));

        if (change.Flags.HasFlag(HighlightFlags.ScoreQuality90)
            && change.Detail is { PeerCount: >= PeerEliteMinCohort } detail
            && (detail.PeerBetterCount ?? 0) / (double)detail.PeerCount!.Value <= PeerEliteFraction)
        {
            var position = (detail.PeerBetterCount ?? 0) + 1;
            return (PriorityPeerElite, Win(WinKind.PeerElite, chart, change.NewScore,
                rarityShare: position / (double)detail.PeerCount!.Value, rank: position));
        }

        if (change.Flags.HasFlag(HighlightFlags.FolderDebut)
            && change.Detail?.FolderDebutOrdinal is { } ordinal && ordinal <= FolderFirstMaxOrdinal
            && (int)chart.Level >= CompetitiveLevels.Floor(chart.Mix, chart.Type, stats))
            return (PriorityFolderFirst, Win(WinKind.FolderFirst, chart, change.NewScore, rank: ordinal));

        return null;
    }

    private static SignificantWin Win(WinKind kind, Chart chart, int? score, double? rarityShare = null,
        int? rank = null) =>
        new(kind, ChartId: chart.Id, ChartName: chart.Song.Name.ToString(), Difficulty: chart.DifficultyString,
            RarityShare: rarityShare, Rank: rank, Score: score);

    private static bool IsPerfectGame(ScoreHighlightsCapturedEvent.HighlightedChange change) =>
        string.Equals(change.Plate, PerfectGamePlate, StringComparison.OrdinalIgnoreCase);

    private static double PgShare(Guid chartId, RaritySnapshot snapshot) =>
        snapshot.ActivePlayerCount <= 0
            ? 0
            : snapshot.PgHoldersByChart.GetValueOrDefault(chartId) / (double)snapshot.ActivePlayerCount;

    private const int PriorityTitle = 0;
    private const int PriorityPumbilityLevelUp = 1;
    private const int PriorityFolderComplete = 2;
    private const int PriorityFolderProgress = 3;
    private const int PriorityFolderFirst = 4;
    private const int PriorityTopPumbility = 5;
    private const int PriorityNotablePg = 6;
    private const int PriorityPeerElite = 7;
}

internal sealed record RaritySnapshot(
    IReadOnlyDictionary<Guid, int> PgHoldersByChart,
    int ActivePlayerCount);
