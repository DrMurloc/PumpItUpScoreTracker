using ScoreTracker.SharedKernel.Enums;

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

    private static string ArtSet(MixEnum mix)
    {
        return MixProfiles.For(mix).Art.ScoreArtFolder is { } folder ? folder + "/" : string.Empty;
    }
}
