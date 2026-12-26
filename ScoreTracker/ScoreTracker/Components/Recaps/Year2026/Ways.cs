using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Recaps.Year2026;

public static class Ways
{
    public const string ToImport = "/UploadPhoenixScores";

    public static readonly string ToImportPhoenix2 = ToImportOn(MixEnum.Phoenix2);

    public static readonly string ToImportRise = ToImportOn(MixEnum.Rise);

    private static string ToImportOn(MixEnum mix)
    {
        return $"/Mix/Set?mix={mix}&redirectUrl={ToImport}";
    }
}
