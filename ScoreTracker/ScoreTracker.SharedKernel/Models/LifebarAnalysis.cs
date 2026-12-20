using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class LifebarAnalysis
{
    public const int VisibleLife = 1000;

    public const int StartingLife = 500;

    private const int SettleCycleCap = 900;
    private const int SettleStableStreak = 25;

    public static int SettlePoint(DifficultyLevel level, Judgment filler, Judgment breakJudgment, int combo)
    {
        var sim = new LifebarSimulator(level, true);
        var last = -1;
        var stable = 0;
        for (var cycle = 0; cycle < SettleCycleCap; cycle++)
        {
            for (var i = 0; i < combo; i++) sim.ApplyJudgment(filler);
            sim.ApplyJudgment(breakJudgment);
            if (sim.CurrentLife <= 0) return 0;

            if (sim.CurrentLife == last)
            {
                if (++stable == SettleStableStreak) return sim.CurrentLife;
            }
            else
            {
                last = sim.CurrentLife;
                stable = 0;
            }
        }

        return sim.CurrentLife;
    }

    public static int? BreakEvenCombo(DifficultyLevel level, Judgment filler, Judgment breakJudgment, int threshold)
    {
        for (var combo = 0; combo <= 120; combo++)
            if (SettlePoint(level, filler, breakJudgment, combo) > threshold)
                return combo;

        return null;
    }

    public static int? NotesToThreshold(DifficultyLevel level, Judgment filler, Judgment breakJudgment, int combo,
        int threshold)
    {
        var sim = new LifebarSimulator(level, true);
        sim.ApplyJudgment(breakJudgment);
        var last = sim.CurrentLife;
        var repeats = 0;
        var notes = 0;
        while (true)
        {
            for (var i = 0; i < combo; i++)
            {
                notes++;
                sim.ApplyJudgment(filler);
                if (sim.CurrentLife == sim.MaxLife) return null;
            }

            sim.ApplyJudgment(breakJudgment);
            if (sim.CurrentLife == last)
            {
                if (++repeats == 10) return null;
            }
            else
            {
                last = sim.CurrentLife;
                repeats = 0;
            }

            notes++;
            if (sim.CurrentLife <= threshold) return notes;
        }
    }

    public static int ConsecutiveBreaksToFail(DifficultyLevel level, Judgment breakJudgment, bool fromFullLife)
    {
        var sim = new LifebarSimulator(level, fromFullLife);
        var count = 0;
        while (sim.CurrentLife > 0)
        {
            sim.ApplyJudgment(breakJudgment);
            count++;
        }

        return count;
    }

    public static int NotesToFillBar(DifficultyLevel level, Judgment filler)
    {
        var sim = new LifebarSimulator(level);
        var notes = 0;
        while (sim.CurrentLife < sim.MaxLife)
        {
            sim.ApplyJudgment(filler);
            notes++;
        }

        return notes;
    }

    public static int PreviewDelta(LifebarSimulator sim, Judgment judgment, int times)
    {
        var probe = sim.Fork();
        var before = probe.CurrentLife;
        for (var i = 0; i < times; i++) probe.ApplyJudgment(judgment);
        return probe.CurrentLife - before;
    }

    public static int MissesToFail(LifebarSimulator sim)
    {
        var probe = sim.Fork();
        var misses = 0;
        while (probe.CurrentLife > 0)
        {
            probe.ApplyJudgment(Judgment.Miss);
            misses++;
        }

        return misses;
    }

    public static int OverflowFor(DifficultyLevel level) => new LifebarSimulator(level).MaxLife - VisibleLife;
}
