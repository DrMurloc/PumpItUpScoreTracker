using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Reviews : SitePart
{
    private const string PageId = "tool-review";

    private IJSObjectReference? _script;
    private string? _open;
    private bool _asksWhy;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override void OnInitialized() => _open = new Uri(Site.Uri).Fragment.TrimStart('#');

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _script = await Browser.InvokeAsync<IJSObjectReference>("import", "./js/tool-review.js");
        await _script.InvokeVoidAsync("start", PageId, _open);
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Element("div", All(
            Draw.Box("div style=height:2rem", _script == null ? null! : Drawn),
            Press("Reject", RejectAsync),
            _asksWhy ? Draw.Html("""<div id="why"><textarea aria-label="Why"></textarea></div>""") : null,
            Element("ul", All(Enumerable.Range(1, 30).Select(at => $"tool-{at}").Select(id => Draw.Part<ListRow>(("id", id), ("Title", id), ("IsOpen", id == _open), ("OnClick", Does(() => _open = id)),
                ("Actions", Draw.Part<Button>(("Href", $"/Developers/{id}"), ("ChildContent", Draw.Words($"Manage {id}")))), ("Under", Draw.Words("What it does")))).ToArray()), null, ("class", "piu-list"))), null, ("id", PageId)));
    }

    private async Task RejectAsync()
    {
        _asksWhy = true;
        StateHasChanged();
        await Task.Yield();
        await _script!.InvokeVoidAsync("focus", "#why textarea");
    }
}
