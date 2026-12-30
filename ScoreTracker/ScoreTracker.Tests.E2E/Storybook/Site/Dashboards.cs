using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Dashboards : SitePart
{
    private List<string> _widgets = ["Weekly Charts", "PUMBILITY", "Rivals"];
    private ElementReference _board;
    private DotNetObjectReference<Dashboards>? _self;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _self = DotNetObjectReference.Create(this);
        await Browser.InvokeVoidAsync("dashboardGrid.init", _board, _self);
        StateHasChanged();
    }

    [JSInvokable]
    public void OnWidgetSwapped(string dragged, string target)
    {
        var (from, to) = (_widgets.IndexOf(dragged), _widgets.IndexOf(target));
        (_widgets[from], _widgets[to]) = (target, dragged);
        StateHasChanged();
    }

    [JSInvokable]
    public void OnWidgetMovedToEnd(string dragged)
    {
        _widgets = [.. _widgets.Where(widget => widget != dragged), dragged];
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, _self == null ? null : Drawn);
        builder.OpenElement(1, "div");
        builder.AddAttribute(2, "style", "display:grid;grid-template-columns:repeat(2,12rem);gap:1rem;width:25rem");
        builder.AddElementReferenceCapture(3, board => _board = board);
        builder.AddContent(4, All(_widgets.Select(widget => Element("div", All(Element("span", Draw.Words("::"), null, ("class", "dash-drag-handle"), ("style", "cursor:grab")), Element("b", Draw.Words(widget))), widget,
            ("class", "dash-cell"), ("data-widget-id", widget), ("style", "height:6rem"))).ToArray()));
        builder.CloseElement();
    }
}
