using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Pages.Scores;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Scores : ComponentBase, IDisposable
{
    public const string Failed = "The board didn’t answer.";
    public const string TooLow = "That’s too low for this chart.";

    private static readonly ScoreEntry Mine = new(982_276, PhoenixPlate.TalentedGame);
    private static readonly ScoreEntry MineBroken = new(945_672, ScoreResult.Broken);

    private Timer? _timer;
    private int _ticks;
    private int? _number;
    private int? _judged;
    private string _saved = "";
    private string? _error;
    private bool _fails;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=number", Draw.Words($"[{_number}]")), Draw.Box("p id=judgement", Draw.Words($"[{_judged}]")), Draw.Box("p id=saved", Draw.Words(_saved)))));
        builder.AddContent(1, Draw.Part<ScoreField>(("id", "free"), ("Label", "Free"), ("Mix", MixEnum.Phoenix2), ("Value", _number), ("ValueChanged", EventCallback.Factory.Create<int?>(this, number => _number = number))));
        builder.AddContent(2, Draw.Part<Button>(("id", "fail"), ("OnClick", EventCallback.Factory.Create(this, () => _fails = true)), ("ChildContent", Draw.Words("Fail once"))));
        builder.AddContent(3, Draw.Part<ScoreForm>(("id", "form"), ("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", Mine), ("Error", _error), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, SaveAsync))));
        builder.AddContent(4, Draw.Part<ScoreForm>(("id", "contest"), ("Chart", SampleCharts.Altale), ("Mix", MixEnum.Phoenix2), ("Before", Mine), ("Keep", ScoreKeep.Higher)));
        builder.AddContent(5, Draw.Part<ScoreField>(("id", "judged"), ("Label", "Judged"), ("Mix", MixEnum.Phoenix2), ("Value", _judged), ("Error", _judged < 900_000 ? TooLow : null), ("ValueChanged", EventCallback.Factory.Create<int?>(this, number => _judged = number))));
        builder.AddContent(6, Draw.Box("div id=stills", Stills()));
    }

    private static RenderFragment Stills() => builder =>
    {
        foreach (var typed in new[] { "", "9", "98", "986", "986120", "98612", "000", "099", "1000", "10000", "1000000", "1000001", "9999999" })
            foreach (var mix in new[] { MixEnum.Phoenix2, MixEnum.Rise })
                builder.AddContent(0, Draw.Part<HalfTypedScoreField>(("Label", $"{mix} {typed}"), ("Mix", mix), ("Typed", typed)));
        foreach (var number in new[] { 0, 986, 45_000, 499_999, 945_000, 998_000 }) builder.AddContent(1, Draw.Part<ScoreField>(("Label", $"{number}"), ("Mix", MixEnum.Phoenix), ("Value", number)));
        builder.AddContent(2, Draw.Part<ScoreField>(("Label", "Refused"), ("Mix", MixEnum.Phoenix2), ("Value", 986_540), ("Error", "That chart has no such score.")));
        foreach (var before in new[] { null, Mine, MineBroken })
            foreach (var keep in Enum.GetValues<ScoreKeep>())
                foreach (var typed in new ScoreEntry[] { new(982_276), new(991_000), new(940_000), new(1_000_000), new(991_000, ScoreResult.Broken), new(940_000, ScoreResult.Broken) })
                    builder.AddContent(3, Draw.Part<FilledScoreForm>(("Chart", SampleCharts.Odin), ("Mix", MixEnum.Phoenix2), ("Before", before), ("Keep", keep), ("Typed", typed)));
    };

    private async Task SaveAsync(ScoreEntry score)
    {
        _error = null;
        await Task.Delay(100);
        if (_fails) (_fails, _error) = (false, Failed);
        else _saved += $"{score.Number:N0} {(score.Result.IsBroken ? "Broken" : score.Result.Plate?.GetName() ?? "passed")}. ";
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
