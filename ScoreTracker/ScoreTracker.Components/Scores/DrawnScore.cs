using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

internal sealed record DrawnScore(ScoreEntry Value, MixEnum Mix, ScoreParts Show = ScoreParts.Full, int? CountsFrom = null)
{
    private const string Dot = " · ";
    private const string DotOnTheFirstLine = "\u00a0· ";

    public bool HasEnded => Value.End != null;

    public bool IsBroken => Value.Result.IsBroken;

    public PhoenixLetterGrade? Letter => Value.Grade ?? (Value.Number is { } number && !Mix.UsesLegacyScoring() ? PhoenixScore.From(number).LetterGradeFor(Mix) : null);

    public PhoenixPlate? Plate => Value.Result.Plate is { } plate && Mix.AwardsOf().Contains(plate) ? plate : null;

    public bool IsFull => HasNumber && !Mix.UsesLegacyScoring() && Value.Number == (int)PhoenixScore.Max;

    public string Shape => HasEnded ? "number" : HasArt ? HasNumber ? "stack" : "grade" : "number";

    private bool HasArt => Letter != null && (Show != ScoreParts.NumberOnly || Value.Number == null);

    private bool HasNumber => Value.Number != null && (Show != ScoreParts.GradeOnly || Letter == null);

    private bool GradeAlone => HasArt && Show == ScoreParts.GradeOnly;

    public RenderFragment Inside(IStringLocalizer l) => Value.End is { } end ? EndedBy(end, l) : builder =>
    {
        if (HasArt)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "art");
            builder.AddContent(2, GameMarks.Letter(Letter!.Value, Mix, IsBroken));
            if (!GradeAlone && Plate is { } plate) builder.AddContent(3, GameMarks.Plate(plate, Mix));
            builder.CloseElement();
        }

        if (HasNumber || !HasArt)
        {
            builder.OpenElement(4, "span");
            builder.AddAttribute(5, "class", "n");
            builder.AddAttribute(6, "data-word", (!HasNumber).When());
            builder.AddAttribute(7, "data-count-from", HasNumber ? CountsFrom : null);
            builder.AddContent(8, HasNumber ? Value.Number!.Value.ToString("N0") : IsBroken ? l["Broken"] : l["Passed"]);
            builder.CloseElement();
        }

        if (!IsBroken || !(HasArt || HasNumber)) return;
        builder.OpenElement(9, "span");
        builder.AddAttribute(10, "class", GradeAlone ? "piu-hide" : "broken");
        builder.AddContent(11, l["Broken"]);
        builder.CloseElement();
    };

    public string Aloud(IStringLocalizer l)
    {
        if (Value.End is { } end)
            return !end.Cause.IsNamed ? WordsFor(end, l) : string.Join(" ", new[] { l["Pass {0} ended this stage", TargetOf(end)].Value, end.PercentIn is { } far ? l["{0}% in", far].Value : "" }).TrimEnd();
        var run = Value.Number?.ToString("N0") ?? Letter?.GetName();
        return (run, IsBroken) switch
        {
            (null, _) => IsBroken ? l["Broken"] : l["Passed"],
            (_, true) => l["{0}, broken", run],
            _ => run
        };
    }

    private static string TargetOf(StageEnd end) => end.Cause.PassGrade is { } grade ? grade.GetName() : end.Cause.PassPlate!.Value.GetShorthand();

    private static RenderFragment EndedBy(StageEnd end, IStringLocalizer l) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "n");
        builder.AddAttribute(2, "data-word", "");
        builder.AddAttribute(3, "data-ended", "");
        if (end.Cause.IsNamed) Command(builder, end, l);
        else builder.AddContent(4, WordsFor(end, l).Replace(Dot, DotOnTheFirstLine));
        builder.CloseElement();
    };

    private static void Command(RenderTreeBuilder builder, StageEnd end, IStringLocalizer l)
    {
        var target = TargetOf(end);
        builder.OpenElement(5, "span");
        builder.AddAttribute(6, "class", "art");
        builder.OpenComponent<GameArt>(7);
        builder.AddComponentParameter(8, nameof(GameArt.Art), ArtKind.Command);
        builder.AddComponentParameter(9, nameof(GameArt.Name), $"Pass {target}");
        builder.AddComponentParameter(10, nameof(GameArt.Size), Size.Small);
        builder.AddComponentParameter(11, nameof(GameArt.Hidden), true);
        builder.CloseComponent();
        builder.CloseElement();
        builder.OpenElement(12, "span");
        builder.AddAttribute(13, "class", "piu-hide");
        builder.AddContent(14, l["Pass {0} ended this stage", target]);
        builder.CloseElement();
        if (end.PercentIn is { } far) builder.AddContent(15, $" {l["{0}% in", far]}");
    }

    private static string WordsFor(StageEnd end, IStringLocalizer l) => end.Cause switch
    {
        { IsWalkOff: true } => end.PercentIn is { } at ? l["Walk off · {0}% in", at] : l["Walk off"],
        { IsNonLifebarBreak: true } => end.MaybeTheOtherPad ? l["Stage break · likely a Pass command on the other pad"] : l["Stage break · couldn't determine what caused stage break"],
        _ => end.PercentIn is { } at ? l["Stage break · {0}% in", at] : l["Stage break"]
    };
}
