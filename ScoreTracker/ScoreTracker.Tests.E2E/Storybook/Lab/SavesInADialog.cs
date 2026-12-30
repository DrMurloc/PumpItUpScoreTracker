using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Sections;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SavesInADialog : ComponentBase, IDisposable
{
    private Timer? _timer;
    private int _ticks;
    private TaskCompletionSource<string?> _answer = new();
    private string? _error;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("b id=ticks", Draw.Words(_ticks)));
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Caprice of DJ Otada"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Caprice of DJ Otada"), ("Closes", CloseRule.AskFirst),
            ("ChildContent", Draw.Part<ScoreInPlace>(("id", "form"), ("Chart", SampleCharts.CapriceOfDjOtada), ("Mix", MixEnum.Phoenix2), ("Before", SampleRecords.Mine), ("Starts", SampleRecords.Mine), ("SavesIn", "save"), ("data-focus", ""), ("Error", _error), ("OnSave", EventCallback.Factory.Create<ScoreEntry>(this, SaveAsync)))),
            ("Foot", Draw.All(Draw.Part<Button>(("id", "fail"), ("data-local", ""), ("OnClick", EventCallback.Factory.Create(this, () => _answer.SetResult("It didn’t save."))), ("ChildContent", Draw.Words("Fail"))), Draw.Part<SectionOutlet>(("SectionName", "save"))))));
    }

    private async Task SaveAsync(ScoreEntry score)
    {
        (_answer, _error) = (new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously), null);
        _error = await _answer.Task;
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
