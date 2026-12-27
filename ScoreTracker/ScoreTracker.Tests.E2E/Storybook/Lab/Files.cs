using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Files : ComponentBase, IDisposable
{
    private const long MostItReads = 10_000_000;

    private Timer? _timer;
    private int _ticks;
    private int _tries;
    private string _photo = "nothing";
    private string _scores = "nothing";

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:7rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page-photo", Draw.Words(_photo)), Draw.Box("p id=page-scores", Draw.Words(_scores)))));
        builder.AddContent(1, Draw.Part<FileDrop>(("Label", "Photo"), ("id", "photo"), ("Accept", "image/*"), ("Camera", true), ("OnFile", EventCallback.Factory.Create<IBrowserFile?>(this, async file => _photo = await ReadAsync(file)))));
        builder.AddContent(2, Draw.Part<FileDrop>(("Label", "Scores"), ("id", "scores"), ("Accept", ".csv"), ("MaxMb", 1), ("OnFile", EventCallback.Factory.Create<IBrowserFile?>(this, async file =>
        {
            if (file != null && ++_tries < 3) throw new TimeoutException();
            _scores = await ReadAsync(file);
        }))));
        builder.AddMarkupContent(3, """<p><input id="own" aria-label="A box of the page" /></p><p style="height:60rem"></p>""");
    }

    private static async Task<string> ReadAsync(IBrowserFile? file)
    {
        if (file == null) return "taken away";
        await using var stream = file.OpenReadStream(MostItReads);
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        return $"{file.Name}, {memory.Length == file.Size}";
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
