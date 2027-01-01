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
        if (context.Mixes.AreSeveral) yield break;

        var mix = context.Mixes.Newest;
        var updates = context.Mixes.VersionsOf(mix).All
            .Where(version => context.CountCalled(PqlFields.Version, PqlText.Same(version)) > 0).ToArray();
        if (updates.Length > 1)
            yield return new QuickFilter(QuickFilterKind.New, $"{PqlFields.Version} = {PqlText.Quote(updates[^1])}") { Version = updates[^1] };
        if (mix.GetMixBefore() is { } before && before.HasTheOldScale() == mix.HasTheOldScale())
        {
            yield return Changed(QuickFilterKind.Uprated, PqlLife.Uprated, before);
            yield return Changed(QuickFilterKind.Downrated, PqlLife.Downrated, before);
        }

        if (!context.IsSignedIn) yield break;
        yield return new QuickFilter(QuickFilterKind.NotPassed, $"{PqlFields.Passed} = {PqlFields.No}");
        yield return new QuickFilter(QuickFilterKind.Passed, $"{PqlFields.Passed} = {PqlFields.Yes}");

        QuickFilter Changed(QuickFilterKind kind, string change, MixEnum from)
        {
            var moved = $"{PqlFields.Change} = {PqlText.Quote(change)}";
            var fromThere = $"{moved} and {PqlFields.OnMix} = {PqlText.Quote(PqlFields.MixNames[from])}";
            return new QuickFilter(kind, context.CountOf(moved) == context.CountOf(fromThere) ? moved : fromThere) { MixBefore = from };
        }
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

    private static IEnumerable<string> Asks(PqlContext context, string filter)
    {
        return PqlTree.BetweenTheOuterAnds(context.Read(filter).Tree).Select(AsAsked);
    }

    private static string AsAsked(PqlNode part)
    {
        if (PqlTree.Bare(part) is not PqlCondition { Values: [{ IsASpan: false } value] } condition ||
            !condition.Op.AsksForTheWhole()) return PqlWriter.Write(part);
        var (field, leavesOut) = (condition.Field, condition.Op.LeavesOut());
        if (!leavesOut || field.Kind != PqlKind.YesNo) return $"{field} {(leavesOut ? "<>" : "=")} {PqlWriter.Write(field, value)}";
        return $"{field} = {(value.First.Name == PqlFields.Yes ? PqlFields.No : PqlFields.Yes)}";
    }
}
