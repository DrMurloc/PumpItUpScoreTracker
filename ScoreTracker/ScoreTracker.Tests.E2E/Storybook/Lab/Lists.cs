using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Lists : ComponentBase, IDisposable
{
    private const string AtFirst = "PUMBILITY down";

    private static readonly TimeSpan TakesLong = TimeSpan.FromMilliseconds(700);

    private static readonly Choice<string>[] Orders = [new("PUMBILITY", "PUMBILITY"), new("Level", "Level") { Down = "hardest first", Up = "easiest first" }, new("Played", "Play order") { Up = "first to last" }];

    private static readonly (string Name, string Words, string? Value, int Charts)[] All = [("level", "Level", "S22", 9), ("passed", "Not passed", null, 7), ("artist", "Artist", "USAO", 5)];

    private readonly Dictionary<string, HashSet<string>> _on = new() { ["taken"] = Every(), ["refused"] = Every(), ["slow"] = Every(), ["late"] = Every() };
    private readonly Dictionary<string, SortBy> _sorts = new() { ["taken"] = Read(AtFirst), ["refused"] = Read(AtFirst), ["slow"] = Read(AtFirst), ["late"] = Read(AtFirst) };
    private readonly TaskCompletionSource _counted = new();

    private DateOnly? _day = new(2026, 10, 1);
    private int? _speed = 180;
    private string _name = "gargo";
    private string? _artist = "NIMGO";
    private Timer? _timer;
    private int _ticks;

    [Inject]
    private NavigationManager Site { get; set; } = null!;

    [SupplyParameterFromQuery]
    public string? Sort { get; set; }

    [SupplyParameterFromQuery]
    public string? On { get; set; }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:7rem;overflow:hidden", Draw.All([Draw.Box("b id=ticks", Draw.Words(RendererInfo.IsInteractive ? _ticks : "plain")), .. _on.Keys.Select(name => Draw.Box($"p id={name}-holds style=margin:0", Draw.Words(Holds(name))))])));
        builder.AddContent(1, Draw.Box("div id=refused style=padding:.5rem", Bar("refused", (_, _) => Task.CompletedTask)));
        builder.AddContent(2, Draw.Box("div id=slow style=padding:.5rem", Bar("slow", async (on, sort) =>
        {
            await Task.Delay(TakesLong);
            (_on["slow"], _sorts["slow"]) = (on, sort);
        })));
        builder.AddContent(3, Draw.Box("div id=links style=padding:.5rem", Links));
        builder.AddContent(5, Draw.Box("div id=late style=padding:.5rem", Bar("late", (on, sort) =>
        {
            (_on["late"], _sorts["late"]) = (on, sort);
            return _counted.Task;
        })));
        builder.AddContent(6, Draw.All(Press("put-back", () => _on["late"] = Every()), Press("counted", _counted.SetResult)));
        builder.AddContent(7, Draw.Box("div id=typed style=padding:.5rem", Draw.Part<ListBar>(("CountWords", "7 charts"), ("Filters", Typed.Where(field => field.IsOn).Select(field => new AppliedFilter(field.Name) { Off = EventCallback.Factory.Create(this, field.Off) }).ToArray()),
            ("ChildContent", Draw.Part<FilterPanel>(("CountWords", "Show 7 charts"), ("MoreFields", Draw.All(Typed.Select(field => field.Box).ToArray())))))));
        builder.AddContent(4, Draw.Part<PageFrame>(("ChildContent", Draw.Box("div id=taken style=display:grid;gap:1rem", Draw.All(Bar("taken", Take, Panel), List))), ("Foot", Draw.Part<Dock>())));
    }

    private (string Name, bool IsOn, Action Off, RenderFragment Box)[] Typed =>
    [
        ("Day", _day != null, () => _day = null, Draw.Part<DateField>(("Label", "Day"), ("Value", _day), ("ValueChanged", EventCallback.Factory.Create<DateOnly?>(this, day => _day = day)))),
        ("Speed", _speed != null, () => _speed = null, Draw.Part<NumberField<int>>(("Label", "Speed"), ("Value", _speed), ("ValueChanged", EventCallback.Factory.Create<int?>(this, speed => _speed = speed)))),
        ("Name", _name != "", () => _name = "", Draw.Part<TextField>(("Label", "Name"), ("Value", _name), ("ValueChanged", EventCallback.Factory.Create<string>(this, name => _name = name)))),
        ("Artist", _artist != null, () => _artist = null, Draw.Part<SearchPicker<string>>(("Label", "Artist"), ("Search", (Func<string, CancellationToken, Task<IReadOnlyList<Found<string>>>>)((_, _) => Task.FromResult<IReadOnlyList<Found<string>>>([]))), ("Value", _artist),
            ("ValueChanged", EventCallback.Factory.Create<string?>(this, artist => _artist = artist))))
    ];

    private RenderFragment Press(string id, Action what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(id)));

    private Task Take(HashSet<string> on, SortBy sort)
    {
        (_on["taken"], _sorts["taken"]) = (on, sort);
        return Task.CompletedTask;
    }

    private RenderFragment Bar(string name, Func<HashSet<string>, SortBy, Task> go, RenderFragment? panel = null) => Draw.Part<ListBar>(("CountWords", $"{Found(_on[name])} charts"), ("Sorts", Orders), ("Sort", _sorts[name]), ("Filters", Filters(name, go)), ("ChildContent", panel),
        ("SortChanged", EventCallback.Factory.Create<SortBy>(this, sort => go(_on[name], sort))), ("OnClear", EventCallback.Factory.Create(this, () => go([], _sorts[name]))));

    private AppliedFilter[] Filters(string name, Func<HashSet<string>, SortBy, Task> go) => All.Where(filter => _on[name].Contains(filter.Name)).Select(filter => new AppliedFilter(filter.Words)
    {
        Value = filter.Value, Field = filter.Name, Without = Found(Without(_on[name], filter.Name)), Off = EventCallback.Factory.Create(this, () => go(Without(_on[name], filter.Name), _sorts[name]))
    }).ToArray();

    private RenderFragment Links
    {
        get
        {
            var on = (On ?? "level-passed").Split('-', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            return Draw.Part<ListBar>(("CountWords", $"{Found(on)} charts"), ("Sorts", Orders), ("Sort", Read(Sort ?? AtFirst)), ("SortHref", (SortBy sort) => With("sort", Written(sort).Replace(' ', '-'))), ("ClearHref", With("on", "")),
                ("Filters", All.Where(filter => on.Contains(filter.Name)).Select(filter => new AppliedFilter(filter.Words) { Value = filter.Value, Href = With("on", string.Join('-', Without(on, filter.Name))) }).ToArray()));
        }
    }

    private RenderFragment Panel => Draw.Part<FilterPanel>(("CountWords", $"Show {Found(_on["taken"])} charts"), ("RememberAs", "Lab__MoreFilters"), ("OnClear", EventCallback.Factory.Create(this, () => Take([], _sorts["taken"]))),
        ("Fields", Draw.All(Field("level", "Level", "S22"), Field("passed", "Passed", "Not yet"))), ("MoreFields", Field("artist", "Artist", "USAO")));

    private RenderFragment Field(string name, string words, string answer) => Draw.Part<ChoiceChips<string>>(("Label", words), ("data-field", name), ("Items", new Choice<string>[] { new(name, answer) { Count = Found([.. _on["taken"], name]) } }),
        ("Values", _on["taken"].Where(each => each == name).ToHashSet()), ("ValuesChanged", EventCallback.Factory.Create<IReadOnlySet<string>>(this, picked => Take(picked.Count > 0 ? [.. _on["taken"], name] : Without(_on["taken"], name), _sorts["taken"]))));

    private RenderFragment List => Found(_on["taken"]) == 0
        ? Draw.Part<EmptyState>(("Words", "No charts match these filters"), ("Filters", Filters("taken", Take)))
        : Draw.Html($"<ul id=\"charts\" style=\"height:80rem\">{string.Concat(Enumerable.Range(1, Found(_on["taken"])).Select(chart => $"<li><a href=\"/Lab/Plain?{chart}\">Chart {chart}</a></li>"))}</ul>");

    private static HashSet<string> Every() => [.. All.Select(filter => filter.Name)];

    private static HashSet<string> Without(IEnumerable<string> on, string name) => on.Where(each => each != name).ToHashSet();

    private static int Found(IReadOnlyCollection<string> on) => on.Count == All.Length ? 0 : 60 - All.Where(filter => on.Contains(filter.Name)).Sum(filter => filter.Charts);

    private string Holds(string name) => $"{Written(_sorts[name])}, {string.Join(' ', All.Select(filter => filter.Name).Where(_on[name].Contains))}";

    private static string Written(SortBy sort) => $"{sort.Name} {(sort.Down ? "down" : "up")}";

    private static SortBy Read(string written) => new(written.Split(' ', '-')[0], written.EndsWith("down", StringComparison.Ordinal));

    private string With(string name, string value) => new Uri(Site.GetUriWithQueryParameter(name, value)).PathAndQuery;

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
