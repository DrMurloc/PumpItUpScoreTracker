using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class NoteCountWatch
{
    public static async Task LearnBlankCounts(IChartRepository charts, MixEnum mix,
        IEnumerable<RecordObservedPlaysCommand.ObservedPlay> plays, CancellationToken cancellationToken)
    {
        var teaching = plays
            .Where(p => !p.IsBroken && !p.IsStageBroken &&
                        p.Judgements is { } counts && counts.Perfects != counts.NoteCount)
            .DistinctBy(p => p.ChartId);
        foreach (var play in teaching)
        {
            if ((await FactsFor(charts, mix, play.ChartId, cancellationToken)).NoteCount != null) continue;
            await charts.UpdateNoteCount(mix, play.ChartId, play.Judgements!.NoteCount, cancellationToken);
        }
    }

    public static async Task<ChartFacts> FactsFor(IChartRepository charts, MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        try
        {
            var chart = await charts.GetChart(mix, chartId, cancellationToken);
            return chart == null ? default : new ChartFacts(chart.NoteCount, chart.Level, chart.Type);
        }
        catch (KeyNotFoundException)
        {
            return default;
        }
    }

    public static async Task<int?> NoteCountFor(IChartRepository charts, MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        return (await FactsFor(charts, mix, chartId, cancellationToken)).NoteCount;
    }

    public static StageBreakCause CauseFor(bool isStageBroken, JudgementCounts? judgements, ChartFacts facts,
        MixEnum mix)
    {
        if (!isStageBroken || judgements == null || facts.Type == ChartType.CoOp)
            return StageBreakCause.Unattributed;

        return StageBreakCauseSolver.Solve(judgements.Perfects, judgements.Greats, judgements.Goods,
            judgements.Bads, judgements.Misses, facts.NoteCount, facts.Level, mix);
    }

    public static IReadOnlyList<StageBreakCause> CausesFor(IReadOnlyList<JudgementCounts> streak, ChartFacts facts,
        MixEnum mix)
    {
        if (facts.Type == ChartType.CoOp) return streak.Select(_ => StageBreakCause.Unattributed).ToArray();

        return StageBreakCauseSolver.SolveStreak(streak, facts.NoteCount, facts.Level, mix);
    }

    public static void WarnOnDisagreement(ILogger logger, MixEnum mix, Guid chartId, JudgementCounts? judgements,
        int? noteCount, bool isBroken, bool isStageBroken)
    {
        if (isStageBroken || judgements == null || noteCount == null || judgements.NoteCount == noteCount) return;

        logger.LogWarning(
            "Note count disagreement on chart {ChartId} ({Mix}): the catalog says {NoteCount}, a {Outcome} judged {Judged}",
            chartId, mix, noteCount, isBroken ? "finished fail" : "pass", judgements.NoteCount);
    }
}

internal readonly record struct ChartFacts(int? NoteCount, DifficultyLevel? Level, ChartType? Type = null);
