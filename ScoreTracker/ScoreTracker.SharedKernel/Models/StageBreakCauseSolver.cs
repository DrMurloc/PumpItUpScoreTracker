using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class StageBreakCauseSolver
{
    private const PhoenixLetterGrade LowestPassGrade = PhoenixLetterGrade.A;

    public const int WalkOffMissFloor = 51;

    private const double ScoreScale = 1_000_000.0;
    private const double NoteShare = 0.995;
    private const double ComboShare = 0.005;

    private const double FloorTolerance = 1e-6;

    private static readonly Judgment[] ScoreMovingJudgments =
        { Judgment.Great, Judgment.Good, Judgment.Bad, Judgment.Miss };

    public static StageBreakCause Solve(int perfects, int greats, int goods, int bads, int misses,
        int? noteCount, DifficultyLevel? level, MixEnum mix)
    {
        if (misses >= WalkOffMissFloor) return StageBreakCause.WalkedOff;

        if (level == null) return StageBreakCause.Unattributed;

        if (LifeRemaining(perfects, greats, bads, misses, level.Value) <= 0)
            return StageBreakCause.Unattributed;
        if (MinimalEndingLife(perfects + greats, bads, misses, level.Value) <= 0)
            return StageBreakCause.Unattributed;

        return new StageBreakCause(true,
            BrokenPlate(greats, goods, bads, misses),
            NamedGrade(perfects, greats, goods, bads, misses, noteCount, mix));
    }

    public static IReadOnlyList<StageBreakCause> SolveStreak(IReadOnlyList<JudgementCounts> runs, int? noteCount,
        DifficultyLevel? level, MixEnum mix)
    {
        var causes = runs
            .Select(run => Solve(run.Perfects, run.Greats, run.Goods, run.Bads, run.Misses, noteCount, level, mix))
            .ToArray();
        var candidates = Enumerable.Range(0, runs.Count)
            .Where(i => causes[i].IsNonLifebarBreak && causes[i].IsNamed)
            .ToArray();
        if (candidates.Length < 2) return causes;

        IEnumerable<PhoenixPlate> sharedPlates = Plates(runs[candidates[0]]);
        foreach (var i in candidates.Skip(1)) sharedPlates = sharedPlates.Intersect(Plates(runs[i]));
        var plates = sharedPlates.ToArray();

        var notes = noteCount.GetValueOrDefault();
        var grades = Array.Empty<PhoenixLetterGrade>();
        if (notes > 0)
        {
            IEnumerable<PhoenixLetterGrade> sharedGrades = Crossable(runs[candidates[0]]);
            foreach (var i in candidates.Skip(1)) sharedGrades = sharedGrades.Intersect(Crossable(runs[i]));
            grades = sharedGrades.OrderBy(grade => grade).ToArray();
        }

        if (grades.Length == 0 && plates.Length == 0) return causes;

        PhoenixLetterGrade? named = grades.Length switch
        {
            0 => null,
            1 => grades[0],
            _ => candidates
                .Select(i => EvenlySpreadGuess(runs[i].Perfects, runs[i].Greats, runs[i].Goods, runs[i].Bads,
                    runs[i].Misses, notes, mix, grades))
                .GroupBy(guess => guess)
                .OrderByDescending(votes => votes.Count())
                .ThenByDescending(votes => votes.Key)
                .First().Key
        };
        PhoenixPlate? plate = plates.Length == 0 ? null : plates[0];

        foreach (var i in candidates) causes[i] = causes[i] with { PassPlate = plate, PassGrade = named };
        return causes;

        IReadOnlyList<PhoenixLetterGrade> Crossable(JudgementCounts run)
        {
            return CrossableGrades(run.Perfects, run.Greats, run.Goods, run.Bads, run.Misses, notes, mix);
        }

        IReadOnlyList<PhoenixPlate> Plates(JudgementCounts run)
        {
            return BrokenPlates(run.Greats, run.Goods, run.Bads, run.Misses);
        }
    }

    public static IReadOnlyList<PhoenixLetterGrade> CrossableGrades(int perfects, int greats, int goods, int bads,
        int misses, int noteCount, MixEnum mix)
    {
        if (noteCount <= 0 || perfects + greats + goods + bads + misses > noteCount)
            return Array.Empty<PhoenixLetterGrade>();

        return Enum.GetValues<PhoenixLetterGrade>()
            .Where(grade => grade >= LowestPassGrade)
            .Where(grade => CouldHaveJustCrossed(perfects, greats, goods, bads, misses, noteCount,
                grade.GetMinimumScoreFor(mix)))
            .ToArray();
    }

    public static IReadOnlyList<PhoenixPlate> BrokenPlates(int greats, int goods, int bads, int misses)
    {
        return PhoenixPlateHelperMethods.Tolerances
            .Where(tolerance => tolerance.CountIn(greats, goods, bads, misses) == tolerance.MaxAllowed + 1)
            .Select(tolerance => tolerance.Plate)
            .ToArray();
    }

    private static int LifeRemaining(int perfects, int greats, int bads, int misses, DifficultyLevel level)
    {
        var healed = new LifebarSimulator(level);
        for (var i = 0; i < perfects; i++) healed.ApplyJudgment(Judgment.Perfect);
        for (var i = 0; i < greats; i++) healed.ApplyJudgment(Judgment.Great);

        var lowest = healed.CurrentLife;
        for (var missesFirst = 0; missesFirst <= misses; missesFirst++)
        {
            var run = healed.Fork();
            for (var i = 0; i < missesFirst; i++) run.ApplyJudgment(Judgment.Miss);
            for (var i = 0; i < bads; i++) run.ApplyJudgment(Judgment.Bad);
            for (var i = missesFirst; i < misses; i++) run.ApplyJudgment(Judgment.Miss);
            if (run.CurrentLife < lowest) lowest = run.CurrentLife;
        }

        return lowest;
    }

    private static int MinimalEndingLife(int heals, int bads, int misses, DifficultyLevel level)
    {
        var cap = new LifebarSimulator(level).MaxLife;
        var layer = NextLayer(null, misses, bads, cap);
        for (var h = 0; h < heals; h++)
        {
            var next = NextLayer(layer, misses, bads, cap);
            if (LayersEqual(next, layer)) break;

            layer = next;
        }

        return layer[misses, bads].Min(s => s.Life);
    }

    private static List<(int Life, double Mult)>[,] NextLayer(List<(int Life, double Mult)>[,]? previous,
        int misses, int bads, int cap)
    {
        var layer = new List<(int Life, double Mult)>[misses + 1, bads + 1];
        for (var m = 0; m <= misses; m++)
        for (var b = 0; b <= bads; b++)
        {
            var states = new List<(int Life, double Mult)>();
            if (previous == null)
            {
                if (m == 0 && b == 0) states.Add((500, 0.1));
            }
            else
            {
                foreach (var (life, mult) in previous[m, b])
                    states.Add((Math.Min(life + (int)(10 * mult), cap),
                        Math.Min(mult + 0.016, LifebarSimulator.MaxLifeMultiplier)));
            }

            if (m > 0)
                foreach (var (life, mult) in layer[m - 1, b])
                    states.Add((
                        Math.Max(life + (int)(-500 * (life > 1000 ? 1000 : life) / 2000.0 - 20.0), 0),
                        Math.Max(mult - 0.7, 0.0)));
            if (b > 0)
                foreach (var (life, mult) in layer[m, b - 1])
                    states.Add((Math.Max(life - 50, 0), Math.Max(mult - 0.35, 0.0)));

            layer[m, b] = Pareto(states);
        }

        return layer;
    }

    private static List<(int Life, double Mult)> Pareto(List<(int Life, double Mult)> states)
    {
        states.Sort((a, b) => a.Life != b.Life ? a.Life.CompareTo(b.Life) : a.Mult.CompareTo(b.Mult));
        var frontier = new List<(int Life, double Mult)>();
        var bestMult = double.MaxValue;
        foreach (var state in states)
            if (state.Mult < bestMult - 1e-12)
            {
                frontier.Add(state);
                bestMult = state.Mult;
            }

        return frontier;
    }

    private static bool LayersEqual(List<(int Life, double Mult)>[,] a, List<(int Life, double Mult)>[,] b)
    {
        for (var m = 0; m < a.GetLength(0); m++)
        for (var i = 0; i < a.GetLength(1); i++)
        {
            if (a[m, i].Count != b[m, i].Count) return false;
            for (var s = 0; s < a[m, i].Count; s++)
                if (a[m, i][s] != b[m, i][s])
                    return false;
        }

        return true;
    }

    private static PhoenixPlate? BrokenPlate(int greats, int goods, int bads, int misses)
    {
        var plates = BrokenPlates(greats, goods, bads, misses);
        return plates.Count == 0 ? null : plates[0];
    }

    private static PhoenixLetterGrade? NamedGrade(int perfects, int greats, int goods, int bads, int misses,
        int? noteCount, MixEnum mix)
    {
        if (noteCount is not > 0) return null;

        var crossable = CrossableGrades(perfects, greats, goods, bads, misses, noteCount.Value, mix);
        return crossable.Count switch
        {
            0 => null,
            1 => crossable[0],
            _ => EvenlySpreadGuess(perfects, greats, goods, bads, misses, noteCount.Value, mix, crossable)
        };
    }

    private static PhoenixLetterGrade EvenlySpreadGuess(int perfects, int greats, int goods, int bads, int misses,
        int noteCount, MixEnum mix, IReadOnlyList<PhoenixLetterGrade> candidates)
    {
        var remaining = noteCount - (perfects + greats + goods + bads + misses);
        var breaks = bads + misses;
        var combo = breaks == 0
            ? perfects + greats + remaining
            : Math.Max((perfects + greats + breaks - 1) / breaks, remaining);
        var estimate = ScoreScale * (NoteShare * (perfects + 0.6 * greats + 0.2 * goods + 0.1 * bads + remaining)
                                     + ComboShare * combo) / noteCount;

        foreach (var candidate in candidates)
        {
            double floor = candidate.GetMinimumScoreFor(mix);
            if (floor > estimate) return candidate;
        }

        return candidates[^1];
    }

    private static bool CouldHaveJustCrossed(int perfects, int greats, int goods, int bads, int misses,
        int noteCount, double floor)
    {
        var remainingAfter = noteCount - (perfects + greats + goods + bads + misses);
        var remainingBefore = remainingAfter + 1;
        var noteCredit = perfects + 0.6 * greats + 0.2 * goods + 0.1 * bads;
        var perComboNote = ScoreScale * ComboShare / noteCount;
        var notesAfter = ScoreScale * NoteShare * (noteCredit + remainingAfter) / noteCount;
        var threshold = floor - FloorTolerance;

        foreach (var last in ScoreMovingJudgments)
        {
            var (count, credit) = last switch
            {
                Judgment.Great => (greats, 0.6),
                Judgment.Good => (goods, 0.2),
                Judgment.Bad => (bads, 0.1),
                _ => (misses, 0.0)
            };
            if (count == 0) continue;

            var notesBefore = ScoreScale * NoteShare * (noteCredit - credit + remainingBefore) / noteCount;
            var comboNotes = perfects + greats - (last == Judgment.Great ? 1 : 0);
            var breaks = bads + misses - (last is Judgment.Bad or Judgment.Miss ? 1 : 0);

            if (notesBefore + perComboNote * (comboNotes + remainingBefore) < threshold) continue;
            if (notesAfter + perComboNote * remainingAfter >= threshold) continue;

            for (var running = 0; running <= comboNotes; running++)
            {
                var finishedNotes = comboNotes - running;
                if (breaks == 0 && finishedNotes > 0) continue;

                var finished = breaks == 0 ? 0 : (finishedNotes + breaks - 1) / breaks;
                if (notesBefore + perComboNote * Math.Max(finished, running + remainingBefore) < threshold)
                {
                    var needed = (int)Math.Ceiling((threshold - notesBefore) / perComboNote);
                    if (needed > finishedNotes) continue;

                    finished = Math.Max(finished, needed);
                    if (notesBefore + perComboNote * Math.Max(finished, running + remainingBefore) < threshold)
                        continue;
                }

                var comboAfter = last switch
                {
                    Judgment.Great => Math.Max(finished, running + remainingBefore),
                    Judgment.Good => Math.Max(finished, running + remainingAfter),
                    _ => Math.Max(Math.Max(finished, running), remainingAfter)
                };
                if (notesAfter + perComboNote * comboAfter < threshold) return true;
            }
        }

        return false;
    }
}
