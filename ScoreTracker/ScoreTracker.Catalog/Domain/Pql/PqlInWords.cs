using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlInWords
{
    public static PqlMeaning Of(PqlNode node)
    {
        return PqlTree.Bare(node) switch
        {
            PqlCondition condition => new PqlAsks(condition.Field.Name, PqlOps.Written[condition.Op],
                condition.Values.Select(value => Of(condition.Field, value)).ToArray()),
            PqlNot not => new PqlTurnedRound(Of(not.Of)),
            PqlGroup group => new PqlJoined(group.Items.Select(Of).ToArray(),
                group.Joins.Select(join => join.IsAnd).ToArray()),
            _ => throw new InvalidOperationException("Only a filter that could be read can be said in words.")
        };
    }

    public static IReadOnlyList<PqlMeaning> EachConditionOf(PqlContext context, string text)
    {
        return PqlTree.BetweenTheOuterAnds(PqlTree.WithoutTheUnread(context.Read(text).Tree)).Select(Of).ToArray();
    }

    public static PqlAsked Of(PqlField field, PqlValue value)
    {
        return value.IsNone
            ? new PqlAsked(null)
            : new PqlAsked(Of(field, value.First), value.Last is { } last ? Of(field, last) : null);
    }

    private static PqlAskedEnd Of(PqlField field, PqlAtom atom)
    {
        if (atom.Name != null) return new PqlAskedEnd(atom.Spelled ?? atom.Name);
        return new PqlAskedEnd(PqlWriter.Write(field, atom), field.Kind == PqlKind.Number ? atom.Number : null);
    }
}
