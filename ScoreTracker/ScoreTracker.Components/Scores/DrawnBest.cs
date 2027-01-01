using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal readonly record struct DrawnBest(TrailStop Stop)
{
    private DrawnScore Score => new(Stop.Best!, Stop.Mix);

    public bool IsPassed => !Score.IsBroken;

    public PhoenixLetterGrade? Letter => Score.Letter;

    public int? Number => Stop.Mix.UsesLegacyScoring() && Letter != null ? null : Stop.Best!.Number;

    public ScoreEntry WithoutItsPlate => Number is { } number && !Stop.Mix.UsesLegacyScoring() ? new ScoreEntry(number, IsPassed ? default : ScoreResult.Broken) : Stop.Best!;

    public string Color => Letter is { } letter ? ThemeScales.GradeColor(letter) : InCss.Color("ok");

    public string Style => $"--best:{Color}";

    public static DrawnBest? Of(TrailStop? stop) => stop?.Best == null ? null : new DrawnBest(stop);
}
