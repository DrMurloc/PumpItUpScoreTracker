using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Weekly;

public sealed record SignsOnIt(bool Rival, bool Community, bool Country, bool Imported)
{
    public IEnumerable<PlayerMark> Marks => new[] { (Rival, PlayerMark.Rival), (Community, PlayerMark.Community), (Country, PlayerMark.Country) }.Where(each => each.Item1).Select(each => each.Item2);

    public static SignsOnIt Of(IEnumerable<PlayerMark> marks, bool imported = false)
    {
        var all = marks.ToHashSet();
        return new SignsOnIt(all.Overlaps([PlayerMark.Rival, PlayerMark.Both]), all.Overlaps([PlayerMark.Community, PlayerMark.Both]), all.Contains(PlayerMark.Country), imported);
    }
}
