using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Records : ComponentBase, IDisposable
{
    private Timer? _timer;
    private int _ticks;
    private string _saved = "";
    private ScoreEntry? _card;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:3rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=saved", Draw.Words(_saved)))));
        if (_card == null)
            builder.AddContent(1, Draw.Part<ScoreInPlace>(("id", "plates"), ("data-focus", ""), ("Chart", SampleCharts.CapriceOfDjOtada), ("Mix", MixEnum.Phoenix2), ("Before", SampleRecords.Mine), ("GreatCosts", (double?)SampleRecords.AGreatCosts), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, SaveAsync))));
        else
            builder.AddContent(2, Draw.Part<ResultCard>(("id", "card"), ("Chart", SampleCharts.CapriceOfDjOtada), ("Mix", MixEnum.Phoenix2), ("Now", _card), ("Before", SampleRecords.Mine)));
        builder.AddContent(3, Draw.Part<ScoreInPlace>(("id", "letters"), ("Chart", SampleCharts.CapriceOfDjOtada), ("Mix", MixEnum.XX), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, Note))));
    }

    private async Task SaveAsync(ScoreEntry score)
    {
        await Task.Delay(100);
        Note(score);
        _card = score;
    }

    private void Note(ScoreEntry score) => _saved += $"{score.Number?.ToString("N0") ?? "No number"}, {(score.Result.IsBroken ? "Broken" : score.Result.Plate?.GetName() ?? "passed")}{(score.Grade is { } grade ? $", {grade}" : "")}. ";

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
