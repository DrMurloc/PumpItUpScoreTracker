using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record NamedPerson(RecapPerson Person, PlayerType2026? Type)
{
    private const double ALittleRoom = 1.04;

    public double Width { get; } = TextFace.WidthOf(Person.Name);

    public double WidthOnTwoLines { get; } = OnTwoLines(Person.Name);

    private static double OnTwoLines(string name)
    {
        var parts = TextFace.PartsOf(name);
        return Enumerable.Range(1, parts.Count - 1)
            .Select(first => Math.Max(WidthOf(parts.Take(first)), WidthOf(parts.Skip(first))))
            .Append(TextFace.WidthOf(name)).Min() * ALittleRoom;
    }

    private static double WidthOf(IEnumerable<string> parts)
    {
        return TextFace.WidthOf(string.Join(' ', parts));
    }
}
