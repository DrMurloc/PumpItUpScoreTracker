using System.Globalization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

public readonly record struct Folder(ChartType Type, int? Level)
{
    public static readonly Folder All = new(ChartType.Single, null);

    public override string ToString() => Level is { } level ? $"{Type.GetShortHand()}{level}" : "";

    internal string Code => Level == null ? "all" : ToString().ToLowerInvariant();

    internal static IEnumerable<Folder> Of(ChartType type) => FolderLevels.LevelsFor(type.Category()).Select(level => new Folder(type, level));

    internal static Folder From(string code)
    {
        var letters = code.TakeWhile(char.IsAsciiLetter).Count();
        return int.TryParse(code.AsSpan(letters), NumberStyles.None, CultureInfo.InvariantCulture, out var level) ? new Folder(ChartTypeHelperMethods.ParseChartTypeShortHand(code[..letters]), level) : All;
    }
}
