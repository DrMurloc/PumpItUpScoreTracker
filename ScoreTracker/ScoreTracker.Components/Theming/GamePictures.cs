using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components.Theming;

public static class GamePictures
{
    private const string Root = "https://piuimages.arroweclip.se";

    public static string Bubble(MixEnum? mix, ChartType type, string difficulty)
    {
        var folder = mix is { } known && !IsPerformance(type) ? MixProfiles.For(known).Art.BubbleFolder : null;
        return $"{Root}/difficulty/{In(folder)}{BubbleFile(difficulty)}.png";
    }

    public static string? Bubble(Chart chart) =>
        IsLabel(chart.Mix, chart.Type, chart.Slot, PlayersBesideItsLevel(chart)) ? null : Bubble(chart.Mix, chart.Type, chart.DifficultyString);

    public static bool IsLabel(MixEnum mix, ChartType type, LegacySlot? slot, int? players) =>
        slot != null || players != null || (type == ChartType.HalfDouble && !MixProfiles.For(mix).Art.HasHalfDoubleBubble);

    public static int? PlayersBesideItsLevel(Chart chart) =>
        chart.Type == ChartType.CoOp && chart.Mix.UsesLegacyScoring() && chart.Level != chart.PlayerCount ? chart.PlayerCount : null;

    public static string Letter(PhoenixLetterGrade grade, bool isBroken, MixEnum? mix = null) =>
        $"{Root}/letters/{In(ScoreFolder(mix))}{grade.ToString().ToLower()}{(isBroken ? "_broken" : "")}.png";

    public static string Plate(PhoenixPlate plate, MixEnum? mix = null) =>
        $"{Root}/plates/{In(ScoreFolder(mix))}{plate.GetShorthand().ToLower()}.png";

    public static string PassCommand(PhoenixPlate plate) => $"{Root}/commands/Pass_Plate_{plate.GetShorthand()}.png";

    public static string PassCommand(PhoenixLetterGrade grade) => $"{Root}/commands/Pass_Grade_{grade.GetName()}.png";

    public static string PumbilityLevel(int index) => $"{Root}/pumbility/p2/pumbility_{index:00}.png";

    public static string Logo(MixEnum mix) => mix switch
    {
        MixEnum.RiseArcade => "/img/mixes/rise.png",
        _ => $"/img/mixes/{mix.ToString().ToLowerInvariant()}.png"
    };

    internal static bool IsPerformance(ChartType type) => type is ChartType.SinglePerformance or ChartType.DoublePerformance;

    private static string? ScoreFolder(MixEnum? mix) => mix is { } known ? MixProfiles.For(known).Art.ScoreArtFolder : null;

    private static string In(string? folder) => folder == null ? "" : $"{folder}/";

    private static string BubbleFile(string difficulty)
    {
        var lower = difficulty.ToLower();
        return lower.StartsWith("hd", StringComparison.Ordinal) && !lower.StartsWith("hdb", StringComparison.Ordinal) ? $"hdb{lower[2..]}" : lower;
    }
}
