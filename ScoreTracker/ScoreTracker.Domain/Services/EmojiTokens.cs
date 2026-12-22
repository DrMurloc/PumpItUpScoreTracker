using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Services;

public static class EmojiTokens
{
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
            : $"#DIFFICULTY|{chart.DifficultyString}#";
    }

    private static string ArtSet(MixEnum mix)
    {
        return MixProfiles.For(mix).Art.ScoreArtFolder is { } folder ? folder + "/" : string.Empty;
    }
}
