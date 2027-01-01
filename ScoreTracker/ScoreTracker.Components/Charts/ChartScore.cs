using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components.Theming;

namespace ScoreTracker.Components;

internal static class ChartScore
{
    public static RenderFragment Of(ChartItem item, IStringLocalizer l, bool canBePressed) => builder =>
    {
        if (item.Score is not { } score)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "none");
            builder.AddContent(2, l["Not played"]);
            builder.CloseElement();
        }
        else if (item is { Standing: { } standing, IsTheirs: false, Off: false } && score.End == null)
        {
            builder.OpenComponent<OwnScore>(3);
            builder.AddComponentParameter(4, nameof(OwnScore.Chart), item.Chart);
            builder.AddComponentParameter(5, nameof(OwnScore.Score), score);
            builder.AddComponentParameter(6, nameof(OwnScore.Mix), item.Mix);
            builder.AddComponentParameter(7, nameof(OwnScore.Standing), standing);
            builder.AddComponentParameter(8, nameof(OwnScore.Plain), item.List != null && !canBePressed);
            builder.CloseComponent();
        }
        else
        {
            builder.OpenComponent<Score>(9);
            builder.AddComponentParameter(10, nameof(Score.Value), score);
            builder.AddComponentParameter(11, nameof(Score.Mix), item.Mix);
            if (item.IsOneOfManyMixes && new DrawnScore(score, item.Mix) is { IsBroken: false, Letter: { } letter }) builder.AddAttribute(12, "style", $"--score:{ThemeScales.GradeColor(letter)}");
            builder.CloseComponent();
        }
    };
}
