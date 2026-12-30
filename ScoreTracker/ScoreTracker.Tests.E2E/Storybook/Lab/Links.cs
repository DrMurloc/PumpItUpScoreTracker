using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Links : LabPart, IDisposable
{
    private static readonly string[] Periods = ["Daily", "Weekly", "Monthly"];
    private static readonly string[] Types = ["Arcade", "Remix", "Full"];

    [SupplyParameterFromQuery]
    public string? Period { get; set; }

    [SupplyParameterFromQuery]
    public string? Typed { get; set; }

    [SupplyParameterFromQuery]
    public string? Folder { get; set; }

    private string At => Period ?? Periods[0];

    private HashSet<string> Picked => [.. (Typed ?? Types[0]).Split('-', StringSplitOptions.RemoveEmptyEntries)];

    private Folder Level => Folder is null ? new Folder(ChartType.Single, 20) : Folder == "all" ? ScoreTracker.Components.Folder.All : new Folder(Folder[0] == 'S' ? ChartType.Single : ChartType.Double, int.Parse(Folder[1..]));

    private string _went = "";

    [Inject]
    private IJSRuntime Browser { get; set; } = null!;

    protected override void OnInitialized() => Site.LocationChanged += Went;

    public void Dispose() => Site.LocationChanged -= Went;

    private void Went(object? sender, LocationChangedEventArgs to)
    {
        _went = new Uri(to.Location).Query;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p id=says", Draw.Words($"{At} {string.Join("+", Picked.Order())} {Level}")));
        builder.AddContent(1, Drawn);
        builder.AddContent(2, One("segments", Draw.Part<Segmented<string>>(("Label", "Period"), ("Items", Named(Periods)), ("Value", At), ("ItemHref", (string period) => With("period", period)))));
        builder.AddContent(3, One("heard", Draw.Part<Segmented<string>>(("Label", "Heard"), ("Items", Named(Periods)), ("Value", At), ("ValueChanged", EventCallback.Factory.Create<string>(this, period => Site.NavigateTo(With("period", period)))))));
        builder.AddContent(4, One("chips", Draw.Part<ChoiceChips<string>>(("Label", "Song types"), ("Items", Named(Types)), ("Values", Picked), ("OneStays", true), ("ItemHref", (string type) => With("typed", string.Join('-', Picked.Contains(type) ? Picked.Where(each => each != type) : Picked.Append(type)))))));
        builder.AddContent(5, One("tabs", Draw.Part<Tabs>(("Label", "Weekly Charts"), ("Items", Periods.Select(period => new TabItem(period, With("period", period == Periods[0] ? null : period))).ToArray()))));
        builder.AddContent(6, One("folders", Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Value", Level), ("AllowAll", true), ("IsOff", (Folder folder) => folder is { Type: ChartType.Single, Level: 22 }), ("FolderHref", (Folder folder) => With("folder", folder.Level == null ? "all" : $"{folder}")))));
        builder.AddContent(7, One("pages", Draw.All(Draw.Words("Went to "), Draw.Box("b id=went", Draw.Words(_went)), Draw.All(Enumerable.Range(2, 2).Select(page =>
            Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, () => Browser.InvokeVoidAsync("history.pushState", null, "", With("page", $"{page}")).AsTask())), ("ChildContent", Draw.Words($"Page {page}")))).ToArray()))));
    }

    private string With(string name, string? value) => new Uri(Site.GetUriWithQueryParameter(name, value)).PathAndQuery;

    private static Choice<string>[] Named(string[] names) => names.Select(name => new Choice<string>(name, name)).ToArray();

    private static RenderFragment One(string id, RenderFragment part) => Draw.Box($"div id={id} style=padding:.5rem;max-width:40rem", part);
}
