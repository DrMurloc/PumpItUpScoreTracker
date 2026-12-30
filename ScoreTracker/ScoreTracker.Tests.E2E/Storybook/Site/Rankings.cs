using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.Leaderboards;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Rankings : SitePart
{
    private static readonly LeaderboardLine[] Lines = new[] { "NIGHTJAR", "KESTREL", "WREN" }
        .Select((name, at) => new LeaderboardLine(at + 1, name, Draw.Words(name), "", 100 - at, new PlayerFigures(), new Guid(at + 1, 0, 0, new byte[8]))).ToArray();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, """<link rel="stylesheet" href="_content/MudBlazor/MudBlazor.min.css" /><link rel="stylesheet" href="css/site.css" />""");
        builder.AddContent(1, Draw.Part<LeaderboardList>(("Mix", MixEnum.Phoenix2), ("Title", "Pumbility"), ("Address", new LeaderboardAddress("/Lab/LiveRankings")), ("Players", Lines.Length), ("OpensTo", "Their charts"),
            ("Found", new FoundRows<LeaderboardLine>(Lines, 1, 1)), ("Columns", new[] { new LeaderboardColumn("Chart", _ => Draw.Part<LeaderboardChart>(("Chart", SampleCharts.Odin), ("Opens", true))) })));
        builder.AddMarkupContent(2, """<script src="js/open-rows.js"></script>""");
        builder.AddContent(3, Draw.Live<OpenedRankings>());
    }
}

public sealed class OpenedRankings : SitePart
{
    private readonly List<string> _open = [];
    private string _chart = "none";
    private bool _isUp;

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await Browser.InvokeVoidAsync("openRows.register", DotNetObjectReference.Create(this));
        _isUp = true;
        StateHasChanged();
    }

    [JSInvokable]
    public bool Toggle(string player)
    {
        var opens = !_open.Remove(player);
        if (opens) _open.Add(player);
        StateHasChanged();
        return opens;
    }

    [JSInvokable]
    public void ShowChart(string chart)
    {
        _chart = chart;
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(_isUp ? Drawn : null, Draw.Box("p id=chart", Draw.Words(_chart))));
        foreach (var player in _open)
        {
            builder.OpenElement(1, "div");
            builder.SetKey(player);
            builder.AddAttribute(2, "class", "lb-open");
            builder.AddAttribute(3, "id", $"open-{player}");
            builder.AddContent(4, "Their charts");
            builder.CloseElement();
        }
    }
}
