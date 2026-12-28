using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Things;

public sealed record WhoHasIt(IReadOnlyList<RecapPerson> Known, IReadOnlyList<RecapPerson> EverybodyElse, int More)
{
    public int Private => Math.Max(0, More - EverybodyElse.Count);

    public static WhoHasIt Of(OpenedRecap recap, Thing thing, IEnumerable<Guid>? known = null)
    {
        var named = (known == null ? recap.KnownWith(thing) : known.Select(recap.PersonOf).OfType<RecapPerson>())
            .Where(person => person != recap.Player).ToArray();
        return new WhoHasIt(named,
            recap.IsWhole ? recap.EverybodyWith(thing).Except(named.Append(recap.Player)).ToArray() : Array.Empty<RecapPerson>(),
            Math.Max(0, thing.Holders - named.Length - (thing.IsYours ? 1 : 0)));
    }
}
