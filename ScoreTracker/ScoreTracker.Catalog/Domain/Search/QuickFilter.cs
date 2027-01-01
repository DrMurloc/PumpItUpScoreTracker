using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed record QuickFilter(QuickFilterKind Kind, string Filter)
{
    public string? Version { get; private init; }

    public MixEnum? MixBefore { get; private init; }

    private bool IsAboutThePlayer => Kind is QuickFilterKind.NotPassed or QuickFilterKind.Passed;

    public static IEnumerable<QuickFilter> OfferedFor(PqlContext context)
    {
        return Enum.GetValues<QuickFilterKind>().Select(kind => Of(kind, context)).OfType<QuickFilter>();
    }

    public static QuickFilter? Of(QuickFilterKind kind, PqlContext context)
    {
        var mixes = context.Mixes;
        var looked = mixes.AreSeveral ? mixes.Each.Where(mixes.HasCharts).ToArray() : mixes.Each;
        if (looked is not [var mix, ..]) return null;

        var there = mixes.AreSeveral ? $" and {PqlFields.OnMix} = {Named(mix)}" : "";
        return kind switch
        {
            QuickFilterKind.New => NewOn(),
            QuickFilterKind.Uprated => Changed(PqlLife.Uprated),
            QuickFilterKind.Downrated => Changed(PqlLife.Downrated),
            _ when !context.IsSignedIn => null,
            _ when !mixes.AreSeveral => new QuickFilter(kind, $"{PqlFields.Passed} = {(kind == QuickFilterKind.Passed ? PqlFields.Yes : PqlFields.No)}"),
            _ when mixes.AreAll => new QuickFilter(kind, $"{PqlFields.PassedOn} {(kind == QuickFilterKind.Passed ? "<>" : "=")} none"),
            _ => new QuickFilter(kind, $"{PqlFields.PassedOn} {(kind == QuickFilterKind.Passed ? "in" : "notin")} ({Listed(looked)})")
        };

        QuickFilter? NewOn()
        {
            var updates = mixes.VersionsOf(mix).All.Where(version => mixes.Column(PqlFields.Version)
                .ChartsCalled(PqlText.Same(version)).Any(mixes.On(mix).Holds)).ToArray();
            return updates.Length < 2
                ? null
                : new QuickFilter(kind, $"{PqlFields.Version} = {PqlText.Quote(updates[^1])}{there}") { Version = updates[^1] };
        }

        QuickFilter? Changed(string change)
        {
            if (mix.GetMixBefore() is not { } before || before.HasTheOldScale() != mix.HasTheOldScale()) return null;
            var moved = $"{PqlFields.Change} = {PqlText.Quote(change)}{there}";
            var fromThere = $"{moved} and {PqlFields.OnMix} = {Named(before)}";
            return new QuickFilter(kind, context.CountOf(moved) == context.CountOf(fromThere) ? moved : fromThere) { MixBefore = before };
        }
    }

    public static IReadOnlyList<QuickFilter> LitIn(PqlContext context, IEnumerable<QuickFilter> offered, string filter)
    {
        var (lit, left) = (new List<QuickFilter>(), filter);
        foreach (var each in offered.OrderByDescending(each => each.Filter.Length))
        {
            if (!each.IsIn(context, left)) continue;
            lit.Add(each);
            left = each.TakenOutOf(context, left);
        }

        return lit;
    }

    public bool IsInsteadOf(QuickFilter other)
    {
        return IsAboutThePlayer == other.IsAboutThePlayer;
    }

    public bool IsIn(PqlContext context, string filter)
    {
        return Asks(context, Filter).ToHashSet().IsSubsetOf(Asks(context, filter));
    }

    public bool Says(PqlContext context, PqlNode part)
    {
        return Asks(context, Filter).Contains(AsAsked(part));
    }

    public string TakenOutOf(PqlContext context, string filter)
    {
        var own = Asks(context, Filter).ToHashSet();
        return PqlPhrases.CutAll(context, filter, PqlTree.BetweenTheOuterAnds(context.Read(filter).Tree)
            .Where(part => own.Contains(AsAsked(part))).Select(part => part.Place)).Trim();
    }

    private static string Listed(IReadOnlyList<MixEnum> mixes)
    {
        return string.Join(", ", mixes.Where(mix => !mix.IsBesideTheMainLine()).Reverse()
            .Concat(mixes.Where(mix => mix.IsBesideTheMainLine())).Select(Named));
    }

    private static string Named(MixEnum mix)
    {
        return PqlText.Quote(PqlFields.MixNames[mix]);
    }

    private static IEnumerable<string> Asks(PqlContext context, string filter)
    {
        return PqlTree.BetweenTheOuterAnds(context.Read(filter).Tree).Select(AsAsked);
    }

    private static string AsAsked(PqlNode part)
    {
        if (PqlTree.Bare(part) is not PqlCondition condition || !condition.Op.AsksForTheWhole() ||
            condition.Values.Any(value => value.IsASpan)) return PqlWriter.Write(part);
        var (field, leavesOut) = (condition.Field, condition.Op.LeavesOut());
        if (leavesOut && field.Kind == PqlKind.YesNo && condition.Values is [var answer])
            return $"{field} = {(answer.First.Name == PqlFields.Yes ? PqlFields.No : PqlFields.Yes)}";
        var values = condition.Values.Select(value => PqlWriter.Write(field, value)).Order(StringComparer.Ordinal);
        return $"{field} {(leavesOut ? "<>" : "=")} {string.Join(", ", values)}";
    }
}
