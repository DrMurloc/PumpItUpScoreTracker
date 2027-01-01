using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlLevels
{
    public static IReadOnlyList<PqlValue> Together(IReadOnlyList<PqlValue> values)
    {
        return values.GroupBy(value => value.First.Level!.Value.Side).SelectMany(OnOneSide).ToArray();
    }

    public static void Shorten(PqlCondition condition)
    {
        if (condition.Field.Kind != PqlKind.Level || condition.Values.Any(value => value.IsNone)) return;
        var values = Together(condition.Values);
        condition.Values = values;
        if (condition.Op == PqlOp.In && values is [{ IsASpan: true }]) condition.Op = PqlOp.Between;
    }

    private static IEnumerable<PqlValue> OnOneSide(IGrouping<PqlSide, PqlValue> side)
    {
        if (side.Any(value => value.IsAWholeSide)) return [new PqlValue(PqlAtom.Of(new PqlLevel(side.Key, null)))];
        var numbers = side.SelectMany(value =>
        {
            var from = value.First.Level!.Value.Number!.Value;
            var to = (value.Last ?? value.First).Level!.Value.Number!.Value;
            return Enumerable.Range(from, to - from + 1);
        }).Distinct().Order().ToArray();
        return numbers.Select((number, i) => (Number: number, Run: number - i)).GroupBy(level => level.Run)
            .Select(run =>
            {
                var (first, last) = (run.First().Number, run.Last().Number);
                return new PqlValue(PqlAtom.Of(new PqlLevel(side.Key, first)),
                    first == last ? null : PqlAtom.Of(new PqlLevel(side.Key, last)));
            });
    }

    public static IReadOnlyList<FilterLevel> NamedBy(PqlNode? tree, PqlMixes mixes)
    {
        return NamedBy(PqlTree.BetweenTheOuterAnds(tree), mixes);
    }

    public static IReadOnlyList<FilterLevel> NamedBy(IReadOnlyList<PqlNode> parts, PqlMixes mixes)
    {
        var engine = new PqlEngine(mixes, PqlPlayer.Nobody);
        var aboutLevels = parts.Where(part => IsAboutLevels(part, mixes, engine)).ToArray();
        if (aboutLevels.Length == 0 || parts.Except(aboutLevels).SelectMany(PqlTree.ConditionsOf)
                .Any(condition => condition.Field == PqlFields.Level)) return [];

        var charts = aboutLevels.Select(engine.Find).Aggregate((one, other) => one.And(other));
        return mixes.Folders.Where(folder => mixes.In(folder).CountWith(charts) > 0)
            .Select(folder => new FilterLevel(folder.Side, folder.Number)).ToArray();
    }

    public static bool IsAboutLevels(PqlNode part, PqlMixes mixes, PqlEngine engine)
    {
        return PqlTree.ConditionsOf(part).All(condition =>
            (condition.Field == PqlFields.Level && !NamesAnOldLevel(condition)) ||
            (condition.Field == PqlFields.Type && KeepsWholeFolders(engine.Find(condition), mixes)));
    }

    public static bool NamesAnOldLevel(PqlCondition condition)
    {
        return condition.Values.Any(value => value.First.Level?.Side.OldName() != null);
    }

    private static bool KeepsWholeFolders(PqlChartSet charts, PqlMixes mixes)
    {
        return mixes.Folders.Select(mixes.In).All(folder =>
            folder.CountWith(charts) is var kept && (kept == 0 || kept == folder.CountWith(mixes.All)));
    }
}
