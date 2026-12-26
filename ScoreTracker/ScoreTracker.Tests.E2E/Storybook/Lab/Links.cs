using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Links : ComponentBase
{
    private static readonly string[] Periods = ["Daily", "Weekly", "Monthly"];
    private static readonly string[] Types = ["Arcade", "Remix", "Full"];
    private static readonly Column<ChartItem>[] Columns = [new("Length", item => item.Chart.Song.Duration.ToString(@"m\:ss")) { Number = true, SortKey = item => item.Chart.Song.Duration }];
    private static readonly ChartItem[] Charts = SampleScores.All.Take(3).Select(score => score.In(MixEnum.Phoenix2)).ToArray();

    [Inject]
    private NavigationManager Site { get; set; } = null!;

    [SupplyParameterFromQuery]
    public string? Period { get; set; }

    [SupplyParameterFromQuery]
    public string? Typed { get; set; }

    [SupplyParameterFromQuery]
    public string? Folder { get; set; }

    [SupplyParameterFromQuery]
    public string? Sort { get; set; }

    [SupplyParameterFromQuery]
    public int? Page { get; set; }

    private string At => Period ?? Periods[0];

    private HashSet<string> Picked => [.. (Typed ?? Types[0]).Split('-', StringSplitOptions.RemoveEmptyEntries)];

    private Folder Level => Folder is null ? new Folder(ChartType.Single, 20) : Folder == "all" ? ScoreTracker.Components.Folder.All : new Folder(Folder[0] == 'S' ? ChartType.Single : ChartType.Double, int.Parse(Folder[1..]));

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("p id=says", Draw.Words($"{At} {string.Join("+", Picked.Order())} {Level} {Sort} {Page ?? 1}")));
        builder.AddContent(1, Draw.Box("b id=ticks", Draw.Words(RendererInfo.IsInteractive ? "live" : "plain")));
        builder.AddContent(2, One("segments", Draw.Part<Segmented<string>>(("Label", "Period"), ("Items", Named(Periods)), ("Value", At), ("ItemHref", (string period) => With("period", period)))));
        builder.AddContent(3, One("heard", Draw.Part<Segmented<string>>(("Label", "Heard"), ("Items", Named(Periods)), ("Value", At), ("ValueChanged", EventCallback.Factory.Create<string>(this, period => Site.NavigateTo(With("period", period)))))));
        builder.AddContent(4, One("chips", Draw.Part<ChoiceChips<string>>(("Label", "Song types"), ("Items", Named(Types)), ("Values", Picked), ("OneStays", true), ("ItemHref", (string type) => With("typed", string.Join('-', Picked.Contains(type) ? Picked.Where(each => each != type) : Picked.Append(type)))))));
        builder.AddContent(5, One("tabs", Draw.Part<Tabs>(("Label", "Weekly Charts"), ("Items", Periods.Select(period => new TabItem(period, With("period", period == Periods[0] ? null : period))).ToArray()))));
        builder.AddContent(6, One("folders", Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Value", Level), ("AllowAll", true), ("IsOff", (Folder folder) => folder is { Type: ChartType.Single, Level: 22 }), ("FolderHref", (Folder folder) => With("folder", folder.Level == null ? "all" : $"{folder}")))));
        builder.AddContent(7, One("charts", Draw.Part<ChartList>(("Items", Charts), ("Density", UiDensity.Table), ("Columns", Columns), ("Empty", "No charts"), ("Sort", Sort is null ? null : new SortBy(Sort.Split('-')[0], Sort.EndsWith("down", StringComparison.Ordinal))),
            ("SortHref", (SortBy sort) => With("sort", $"{sort.Name}-{(sort.Down ? "down" : "up")}")))));
        builder.AddContent(8, One("pager", Draw.Part<Pager>(("Page", Page ?? 1), ("Count", 500), ("PageHref", (int page) => With("page", $"{page}")))));
    }

    private string With(string name, string? value) => new Uri(Site.GetUriWithQueryParameter(name, value)).PathAndQuery;

    private static Choice<string>[] Named(string[] names) => names.Select(name => new Choice<string>(name, name)).ToArray();

    private static RenderFragment One(string id, RenderFragment part) => Draw.Box($"div id={id} style=padding:.5rem;max-width:40rem", part);
}
