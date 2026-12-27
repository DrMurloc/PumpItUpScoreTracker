using MediatR;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record SessionShown(SessionInShort Session, bool IsExample)
{
    public const int Scores = 3;

    private const int MilestonesBesideHardmodes = 4;

    private static readonly MilestoneKind[] InShort =
    {
        MilestoneKind.PumbilityGain, MilestoneKind.SinglesCompetitiveGain, MilestoneKind.DoublesCompetitiveGain,
        MilestoneKind.TitleCompleted, MilestoneKind.FolderPassLamp, MilestoneKind.FolderGradeLamp, MilestoneKind.FolderPlateLamp
    };

    private readonly Guid[] _charts = Session.Scores.Where(score => score.Chart != null)
        .GroupBy(score => score.Row.ChartId)
        .OrderBy(chart => chart.All(score => score.Row.IsBroken))
        .ThenByDescending(chart => chart.Any(score => score.Flags.HasFlag(HighlightFlags.HardmodeTop50)))
        .ThenByDescending(chart => chart.Any(score => score.IsFlagged))
        .ThenByDescending(chart => (int)chart.First().Chart!.Level)
        .Take(Scores)
        .OrderByDescending(chart => (int)chart.First().Chart!.Level)
        .Select(chart => chart.Key).ToArray();

    public static async Task<SessionShown> LatestAsync(Guid player, SessionBreakdownBuilder sessions, IMediator mediator)
    {
        var latest = await sessions.Latest(player, MixEnum.Phoenix2, CancellationToken.None);
        return latest != null && latest.Scores.Any(score => score.Chart != null) ? new SessionShown(latest, false) : await ExampleAsync(mediator);
    }

    public IReadOnlyList<PlayerMilestoneRecord> MilestonesWith(bool hardmode)
    {
        var seen = Session.SeenWith(hardmode).Milestones.OrderBy(milestone => milestone.Kind).ToArray();
        var hardmodes = seen.Where(milestone => HardmodeVisibility.IsHardmode(milestone.Kind)).ToArray();
        return seen.Where(milestone => InShort.Contains(milestone.Kind)).Take(MilestonesBesideHardmodes)
            .Concat(hardmodes.FirstOrDefault()?.Kind == MilestoneKind.HardmodePumbilityGain ? hardmodes.Take(1) : hardmodes)
            .ToArray();
    }

    public IReadOnlyList<SessionScore> ScoresWith(bool hardmode)
    {
        var seen = Session.SeenWith(hardmode).Scores;
        var highlights = SessionHighlights.ByChart(seen);
        return _charts.Select(chart => highlights.FirstOrDefault(score => score.Row.ChartId == chart)
                                       ?? seen.Where(score => score.Row.ChartId == chart).OrderBy(score => score.Row.IsBroken).ThenByDescending(score => score.Row.OccurredAt).First()).ToArray();
    }

    private static async Task<SessionShown> ExampleAsync(IMediator mediator)
    {
        var three = await ScoreShown.ASessionsExamplesAsync(MixEnum.Phoenix2, mediator);
        var scores = three.Zip(new (ScoreEventClassification Was, int? Before, HighlightFlags Flags, HighlightDetail Detail)[]
        {
            (ScoreEventClassification.Played, null, HighlightFlags.PumbilityTop50 | HighlightFlags.HardmodeTop50, new HighlightDetail(PumbilityRank: 2, PumbilityGain: 4.9, HardmodeRank: 3)),
            (ScoreEventClassification.Upscore, 4_210, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 17)),
            (ScoreEventClassification.NewPass, null, HighlightFlags.None, new HighlightDetail())
        }, (shown, earned) => new SessionScore(
            new RecentSessionsPage.ScoreEventRecord(shown.Chart.Id, default, shown.Score, shown.Plate?.GetName(), false, string.Empty, null, earned.Was, shown.Score - earned.Before),
            shown.Chart, earned.Flags, earned.Detail));
        return new SessionShown(new SessionInShort(new[]
        {
            Moved(MilestoneKind.PumbilityGain, 17_712, 17_738), Moved(MilestoneKind.SinglesCompetitiveGain, 21.4, 21.5), Moved(MilestoneKind.HardmodePumbilityGain, 9_312, 9_480, "48|1")
        }, scores.ToArray()), true);

        static PlayerMilestoneRecord Moved(MilestoneKind kind, double from, double to, string? detail = null) => new(kind, null, default, from, to, null, detail);
    }
}
