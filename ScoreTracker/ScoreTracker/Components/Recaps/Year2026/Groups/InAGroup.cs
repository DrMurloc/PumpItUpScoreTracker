using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed class InAGroup(RecapPerson? person, PlayerType2026? type, bool isYou = false)
{
    private const double AboveTheHead = 40.7;

    public RecapPerson? Person { get; } = person;

    public PlayerType2026? Type { get; } = type;

    public bool IsYou { get; } = isYou;

    public double NameWidth { get; } = TextFace.WidthOf(person?.Name ?? string.Empty);

    public double High { get; } = (AboveTheHead - Poses.Of(type).HighestPoint) / Pose.Width;

    public int LinesOfTheName(double wide)
    {
        var lines = 1;
        var used = 0d;
        foreach (var width in TextFace.PartsOf(Person?.Name ?? string.Empty).Select(TextFace.WidthOf))
        {
            if (used > 0 && used + width > wide)
            {
                lines++;
                used = 0;
            }

            if (width > wide) lines += (int)Math.Ceiling(width / wide) - 1;
            used += width;
        }

        return lines;
    }
}
