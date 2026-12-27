using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleColorSets
{
    public static readonly IReadOnlyList<PictureChoice> All = new (ScoreColorSystem Set, string Name)[]
        {
            (ScoreColorSystem.JudgementSpectrum, "Judgement spectrum"), (ScoreColorSystem.Classic, "Classic"), (ScoreColorSystem.GradeMetals, "Letter-grade metals"), (ScoreColorSystem.Podium, "Podium"),
            (ScoreColorSystem.SingleHue, "Single hue"), (ScoreColorSystem.ResultScreen, "Result screen"), (ScoreColorSystem.ThreeSteps, "Three steps"), (ScoreColorSystem.ActualGrade, "Actual letter grade"), (ScoreColorSystem.None, "No color")
        }
        .Select(each => new PictureChoice($"{each.Set}", each.Name) { Drawn = ColorSetPicture.Of(each.Set), Group = each.Set is ScoreColorSystem.ActualGrade or ScoreColorSystem.None ? null : "Peer standing" }).ToArray();
}
