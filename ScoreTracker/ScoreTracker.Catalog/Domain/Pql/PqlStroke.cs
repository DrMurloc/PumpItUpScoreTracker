using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlStroke(PqlContext context)
{
    private readonly PqlEngine _nobody = new(context.Mix, PqlPlayer.Nobody);

    private readonly record struct Run(PqlSide Side, int? From, int To, bool ReachesTheLowest, bool ReachesTheHighest);

    public string With(string text, IReadOnlyList<FilterLevel> levels)
    {
        var folders = levels.Select(level => (level.Side, level.Number)).Intersect(context.Mix.Folders).ToHashSet();
        var by = Shortest(folders);
        var read = context.Read(text);
        if (!read.IsFine)
        {
            text = PqlWriter.Write(PqlTree.WithoutTheUnread(read.Tree));
            read = context.Read(text);
        }

        if (read.Tree == null) return by;
        var top = PqlTree.BetweenTheOuterAnds(read.Tree);
        var mine = top.Where(part => PqlLevels.IsAboutLevels(part, context.Mix, _nobody)).ToArray();
        var asksElsewhere = top.Except(mine).SelectMany(PqlTree.ConditionsOf)
            .Any(condition => condition.Field == PqlFields.Level);
        if (mine.Length == 0 || asksElsewhere)
            return by == "" ? text.Trim() : $"{by} and {InFront(read.Kept)}";

        text = PqlPhrases.CutAll(context, text, mine.Skip(1).Select(part => part.Place));
        var place = mine[0].Place;
        return by == ""
            ? PqlPhrases.Drop(new PqlSource(text, context.Words), place)
            : (text[..place.From] + by + text[place.To..]).Trim();
    }

    private string InFront(string kept)
    {
        return PqlPhrases.NeedsBracketsBesideAnAnd(context.Read(kept).Tree) ? $"({kept})" : kept;
    }

    private IReadOnlyList<int> On(ChartTypeCategory side)
    {
        return context.Mix.Folders.Where(folder => folder.Side == side).Select(folder => folder.Number).ToArray();
    }

    private string Shortest(IReadOnlySet<(ChartTypeCategory Side, int Number)> folders)
    {
        var all = context.Mix.Folders;
        if (folders.Count == 0 || folders.Count == all.Count) return "";
        var sides = Enum.GetValues<ChartTypeCategory>();
        var full = sides.Where(side => On(side).Count > 0 && On(side).All(number => folders.Contains((side, number))))
            .ToArray();
        if (full.Sum(side => On(side).Count) == folders.Count)
        {
            var others = sides.Except(full).Where(side => On(side).Count > 0).ToArray();
            if (full.Length == 1) return Level(PqlOp.Is, Whole(full[0]));
            if (others.Length == 1) return Level(PqlOp.IsNot, Whole(others[0]));
        }

        var apart = sides.SelectMany(side => RunsOn(side, folders, full.Contains(side))).ToArray();
        var ways = WaysToWrite(apart).ToList();
        if (Together(folders) is { } pairs)
            ways.AddRange(WaysToWrite([
                ..pairs, ..RunsOn(ChartTypeCategory.CoOp, folders, full.Contains(ChartTypeCategory.CoOp))
            ]));
        var left = all.Except(folders).ToHashSet();
        if (left.Count < folders.Count && WithoutThese(left) is { } without) ways.Add(without);
        return ways.MinBy(way => way.Length)!;
    }

    private string? WithoutThese(IReadOnlySet<(ChartTypeCategory Side, int Number)> left)
    {
        return PqlReader.Read(Shortest(left), context.Words, isSignedIn: true).Tree is PqlCondition
        {
            Op: PqlOp.Is or PqlOp.In or PqlOp.Between
        } condition
            ? PqlWriter.Write(new PqlCondition(condition.Field,
                condition.Op == PqlOp.Is ? PqlOp.IsNot : PqlOp.NotIn, condition.Values))
            : null;
    }

    private IEnumerable<Run> RunsOn(ChartTypeCategory side, IReadOnlySet<(ChartTypeCategory Side, int Number)> folders,
        bool isWhole)
    {
        var numbers = On(side);
        if (isWhole) return numbers.Count == 0 ? [] : [new Run(PqlSides.Of(side), null, 0, true, true)];
        return Runs(PqlSides.Of(side), numbers, number => folders.Contains((side, number)),
            (one, other) => numbers.ToList().IndexOf(other) == numbers.ToList().IndexOf(one) + 1);
    }

    private static IEnumerable<Run> Runs(PqlSide side, IReadOnlyList<int> numbers, Func<int, bool> isPicked,
        Func<int, int, bool> follows)
    {
        var runs = new List<Run>();
        foreach (var number in numbers.Where(isPicked))
            if (runs.Count > 0 && follows(runs[^1].To, number))
                runs[^1] = runs[^1] with { To = number, ReachesTheHighest = number == numbers[^1] };
            else runs.Add(new Run(side, number, number, number == numbers[0], number == numbers[^1]));
        return runs;
    }

    private IReadOnlyList<Run>? Together(IReadOnlySet<(ChartTypeCategory Side, int Number)> folders)
    {
        var (singles, doubles) = (On(ChartTypeCategory.Single), On(ChartTypeCategory.Double));
        bool IsPicked(ChartTypeCategory side, IReadOnlyList<int> there, int number) =>
            !there.Contains(number) || folders.Contains((side, number));
        var numbers = singles.Union(doubles).Order().ToArray();
        var pairs = Runs(PqlSide.Either, numbers,
                number => IsPicked(ChartTypeCategory.Single, singles, number) &&
                          IsPicked(ChartTypeCategory.Double, doubles, number), (one, other) => other == one + 1)
            .Where(run => Has(run, singles) && Has(run, doubles)).ToArray();
        return pairs.Length > 0 && folders.Where(folder => folder.Side != ChartTypeCategory.CoOp)
            .All(folder => pairs.Any(run => run.From <= folder.Number && folder.Number <= run.To))
            ? pairs
            : null;
    }

    private static bool Has(Run run, IEnumerable<int> numbers)
    {
        return numbers.Any(number => run.From <= number && number <= run.To);
    }

    private static IEnumerable<string> WaysToWrite(IReadOnlyList<Run> runs)
    {
        if (runs.Count != 1) return [Level(PqlOp.In, runs.Select(ValueOf).ToArray())];
        var run = runs[0];
        if (run.From == null || run.From == run.To) return [Level(PqlOp.Is, ValueOf(run))];
        return new[]
        {
            run.ReachesTheHighest ? Level(PqlOp.AtLeast, Of(run.Side, run.From)) : null,
            run.ReachesTheLowest ? Level(PqlOp.AtMost, Of(run.Side, run.To)) : null, Level(PqlOp.Between, ValueOf(run))
        }.OfType<string>();
    }

    private static PqlValue ValueOf(Run run)
    {
        return run.From == null || run.From == run.To
            ? Of(run.Side, run.From)
            : new PqlValue(PqlAtom.Of(new PqlLevel(run.Side, run.From)), PqlAtom.Of(new PqlLevel(run.Side, run.To)));
    }

    private static PqlValue Whole(ChartTypeCategory side)
    {
        return Of(PqlSides.Of(side), null);
    }

    private static PqlValue Of(PqlSide side, int? number)
    {
        return new PqlValue(PqlAtom.Of(new PqlLevel(side, number)));
    }

    private static string Level(PqlOp op, params PqlValue[] values)
    {
        return PqlWriter.Write(new PqlCondition(PqlFields.Level, op, values));
    }
}
