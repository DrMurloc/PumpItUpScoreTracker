using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record Gem(string Color, int Index, int? Level)
{
    private const int LevelsOfEach = 5;
    private const string Pool = "[P.B] ";
    private const string Step = " LV.";
    private const string Highest = "ABYSS ABSOLUTE";
    private const string Star = "M22 11.5 24.6 19.4 32.5 22 24.6 24.6 22 32.5 19.4 24.6 11.5 22 19.4 19.4z";

    private static readonly (string Name, string Color)[] All =
    [
        ("BRONZE", "bronze"), ("SILVER", "silver"), ("GOLD", "gold"), ("PLATINUM", "platinum"), ("DIAMOND", "diamond"), ("RED BERYL", "beryl"), ("ALEXANDRITE", "alexandrite")
    ];

    private static readonly string[] Outside = ["14,1", "30,1", "43,14", "43,30", "30,43", "14,43", "1,30", "1,14"];
    private static readonly string[] Inside = ["16.5,7", "27.5,7", "37,16.5", "37,27.5", "27.5,37", "16.5,37", "7,27.5", "7,16.5"];

    private static readonly string Facets = string.Concat(Outside.Select((corner, at) =>
        $"<path class=\"f{at}\" d=\"M{corner} {Outside[(at + 1) % Outside.Length]} {Inside[(at + 1) % Inside.Length]} {Inside[at]}z\"/>")) + $"<path class=\"table\" d=\"M{string.Join(' ', Inside)}z\"/>";

    public static Gem? Of(string title)
    {
        var name = title.StartsWith(Pool, StringComparison.Ordinal) ? title[Pool.Length..] : title;
        if (name == Highest) return new Gem("abyss", All.Length * LevelsOfEach + 1, null);
        for (var at = 0; at < All.Length; at++)
        {
            var start = All[at].Name + Step;
            if (name.StartsWith(start, StringComparison.Ordinal) && int.TryParse(name[start.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var level) && level is >= 1 and <= LevelsOfEach)
                return new Gem(All[at].Color, at * LevelsOfEach + level, level);
        }

        return null;
    }

    public MarkupString Stone => new(Facets + (Level is { } level ? $"<text x=\"22\" y=\"31.4\" text-anchor=\"middle\">{level}</text>" : $"<path class=\"star\" d=\"{Star}\"/>"));
}
