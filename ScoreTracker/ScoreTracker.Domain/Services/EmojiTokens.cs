using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Services;

public static class EmojiTokens
{
    private static readonly Regex WhichChart = new(@"(#DIFFICULTY\|[A-Za-z]+\d+)\|[0-9a-f]{32}#", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string LetterGrade(MixEnum mix, PhoenixLetterGrade grade, bool isBroken)
    {
        return $"#LETTERGRADE|{ArtSet(mix)}{grade}|{isBroken}#";
    }

    public static string Plate(MixEnum mix, PhoenixPlate? plate)
    {
        return plate == null ? "#PLATE|#" : PlateNamed(mix, plate.Value.ToString());
    }

    public static string PlateNamed(MixEnum mix, string plateName)
    {
        return $"#PLATE|{ArtSet(mix)}{plateName}#";
    }

    public static string Difficulty(Chart chart)
    {
        return chart.Type == ChartType.HalfDouble && MixProfiles.For(chart.Mix).ChartTypes.Contains(ChartType.Double)
            ? chart.DifficultyString
            : chart.Mix.HasHardmode()
                ? $"#DIFFICULTY|{chart.DifficultyString}|{chart.Id:N}#"
                : $"#DIFFICULTY|{chart.DifficultyString}#";
    }

    public static string FolderOf(Chart chart)
    {
        return WithoutTheCharts(Difficulty(chart));
    }

    public static string WithoutTheCharts(string markdown)
    {
        return WhichChart.Replace(markdown, "$1#");
    }

    private static string ArtSet(MixEnum mix)
    {
        return MixProfiles.For(mix).Art.ScoreArtFolder is { } folder ? folder + "/" : string.Empty;
    }
}
