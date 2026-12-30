using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Scores : LabPart
{
    public const string TooLow = "That’s too low for this chart.";

    private static readonly ScoreEntry Mine = new(982_276, PhoenixPlate.TalentedGame);

    private int? _number;
    private int? _judged;
    private string _saved = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Drawn, Draw.Box("p id=number", Draw.Words($"[{_number}]")), Draw.Box("p id=judgement", Draw.Words($"[{_judged}]")), Draw.Box("p id=saved", Draw.Words(_saved)))));
        builder.AddContent(1, Draw.Part<ScoreField>(("id", "free"), ("Label", "Free"), ("Mix", MixEnum.Phoenix2), ("Value", _number), ("ValueChanged", EventCallback.Factory.Create<int?>(this, number => _number = number))));
        builder.AddContent(3, Draw.Part<ScoreForm>(("id", "form"), ("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", Mine), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, SaveAsync))));
        builder.AddContent(5, Draw.Part<ScoreField>(("id", "judged"), ("Label", "Judged"), ("Mix", MixEnum.Phoenix2), ("Value", _judged), ("Error", _judged < 900_000 ? TooLow : null), ("ValueChanged", EventCallback.Factory.Create<int?>(this, number => _judged = number))));
    }

    private async Task SaveAsync(ScoreEntry score)
    {
        await AnswerAsync();
        _saved += $"{score.Number:N0} {(score.Result.IsBroken ? "Broken" : score.Result.Plate?.GetName() ?? "passed")}. ";
    }
}
