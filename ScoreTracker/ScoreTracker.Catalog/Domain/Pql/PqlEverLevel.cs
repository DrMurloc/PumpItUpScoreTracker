using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlEverLevel
{
    public static bool Is(PqlNode part)
    {
        return Asks(part, PqlFields.EverLevel);
    }

    public static bool IsNow(PqlNode part)
    {
        return Asks(part, PqlFields.Level);
    }

    public static PqlNode AsNow(PqlNode part)
    {
        return Is(part) ? About(PqlFields.Level, part) : part;
    }

    public static string Turn(PqlContext context, string text)
    {
        return Parts(context, text).Any(Is) ? Write(context, text, Is, PqlFields.Level) : Write(context, text, IsNow, PqlFields.EverLevel);
    }

    public static string Stroke(PqlContext context, string text, IReadOnlyList<FilterLevel> levels)
    {
        var isOn = Parts(context, text).Any(Is);
        var written = new PqlStroke(context, namesOnlyWhatIsLit: isOn).With(isOn ? Turn(context, text) : text, levels);
        return isOn ? Turn(context, written) : written;
    }

    private static IReadOnlyList<PqlNode> Parts(PqlContext context, string text)
    {
        return PqlTree.BetweenTheOuterAnds(context.Read(text).Tree);
    }

    private static string Write(PqlContext context, string text, Func<PqlNode, bool> which, PqlField by)
    {
        return PqlWriter.Apply(text, Parts(context, text).Where(which)
            .Select(part => new PqlEdit(part.Place.From, part.Place.To, PqlWriter.Write(About(by, part)))));
    }

    private static bool Asks(PqlNode part, PqlField field)
    {
        return PqlTree.Bare(part) is PqlCondition condition && condition.Field == field && condition.Values.All(value => !value.IsNone);
    }

    private static PqlNode About(PqlField field, PqlNode part)
    {
        var condition = (PqlCondition)PqlTree.Bare(part);
        return new PqlCondition(field, condition.Op, condition.Values) { Place = part.Place };
    }
}
