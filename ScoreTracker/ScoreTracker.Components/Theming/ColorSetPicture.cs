using System.Globalization;
using Microsoft.AspNetCore.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components.Theming;

public static class ColorSetPicture
{
    private const int Peers = 94;

    private static readonly int[] Places = [1, 2, 3, 17, 36, 60, 77, 90];

    private static readonly PhoenixLetterGrade[] Letters =
        [PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.SSS, PhoenixLetterGrade.SSPlus, PhoenixLetterGrade.S, PhoenixLetterGrade.AAA, PhoenixLetterGrade.AA, PhoenixLetterGrade.A, PhoenixLetterGrade.B];

    public static RenderFragment Of(ScoreColorSystem set) => builder =>
    {
        var colors = new ScoreColors(set, GlowRule.Off, 0);
        var each = set == ScoreColorSystem.ActualGrade
            ? Letters.Select(letter => (Words: letter.GetName(), Color: (string?)ThemeScales.GradeColor(letter)))
            : Places.Select(place => (Words: string.Create(CultureInfo.InvariantCulture, $"#{place}"), colors.InkOf(place, Peers, null).Color));
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "piu-scorecolors");
        builder.AddAttribute(2, "data-picture", "");
        foreach (var (words, color) in each)
        {
            builder.OpenElement(3, "b");
            builder.AddAttribute(4, "style", $"--score:{color ?? "var(--mix-ink)"}");
            builder.AddContent(5, words);
            builder.CloseElement();
        }

        builder.CloseElement();
    };
}
