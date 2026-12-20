using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class ShareCardImages
{
    private const string Root = "https://piuimages.arroweclip.se";

    public static string DifficultyBubble(MixEnum? mix, ChartType chartType, string difficultyString)
    {
        var folder = chartType is ChartType.SinglePerformance or ChartType.DoublePerformance || mix == null
            ? null
            : MixProfiles.For(mix.Value).Art.BubbleFolder;
        var file = BubbleFileName(difficultyString);
        return folder == null
            ? $"{Root}/difficulty/{file}.png"
            : $"{Root}/difficulty/{folder}/{file}.png";
    }

    private static string BubbleFileName(string difficultyString)
    {
        var lower = difficultyString.ToLower();
        return lower.StartsWith("hd", StringComparison.Ordinal) && !lower.StartsWith("hdb", StringComparison.Ordinal)
            ? $"hdb{lower[2..]}"
            : lower;
    }

    public static string DifficultyBubble(MixEnum mix, ChartType chartType, DifficultyLevel level) =>
        DifficultyBubble(mix, chartType, DifficultyLevel.ToShorthand(chartType, level));

    public static string? DifficultyBubble(Chart chart) =>
        chart.Slot != null ||
        (chart.Type == ChartType.HalfDouble && !MixProfiles.For(chart.Mix).Art.HasHalfDoubleBubble) ||
        (chart.Type == ChartType.CoOp && chart.Mix.UsesLegacyScoring() && chart.Level != chart.PlayerCount)
            ? null
            : DifficultyBubble(chart.Mix, chart.Type, chart.DifficultyString);

    public static string LetterGrade(PhoenixLetterGrade grade, bool isBroken, MixEnum? mix = null)
    {
        var folder = mix == null ? null : MixProfiles.For(mix.Value).Art.ScoreArtFolder;
        var file = $"{grade.ToString().ToLower()}{(isBroken ? "_broken" : "")}.png";
        return folder == null ? $"{Root}/letters/{file}" : $"{Root}/letters/{folder}/{file}";
    }

    public static string Plate(PhoenixPlate plate, MixEnum? mix = null)
    {
        var folder = mix == null ? null : MixProfiles.For(mix.Value).Art.ScoreArtFolder;
        var file = $"{plate.GetShorthand().ToLower()}.png";
        return folder == null ? $"{Root}/plates/{file}" : $"{Root}/plates/{folder}/{file}";
    }
}
