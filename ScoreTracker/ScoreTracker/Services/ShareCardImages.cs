using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class ShareCardImages
{
    public static string DifficultyBubble(MixEnum? mix, ChartType chartType, string difficultyString) =>
        GamePictures.Bubble(mix, chartType, difficultyString);

    public static string DifficultyBubble(MixEnum mix, ChartType chartType, DifficultyLevel level) =>
        GamePictures.Bubble(mix, chartType, DifficultyLevel.ToShorthand(chartType, level));

    public static string? DifficultyBubble(Chart chart) => GamePictures.Bubble(chart);

    public static string LetterGrade(PhoenixLetterGrade grade, bool isBroken, MixEnum? mix = null) =>
        GamePictures.Letter(grade, isBroken, mix);

    public static string Plate(PhoenixPlate plate, MixEnum? mix = null) => GamePictures.Plate(plate, mix);
}
