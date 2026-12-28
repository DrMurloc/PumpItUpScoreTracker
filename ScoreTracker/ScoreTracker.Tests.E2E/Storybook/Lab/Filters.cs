using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Filters : ComponentBase, IDisposable
{
    public const string Empty = "";
    public const string S20 = "level = S20";
    public const string WithAMap = "level between S20-S22 and skill = ";

    private readonly List<string> _heard = [];
    private readonly List<string> _runs = [];

    private Timer? _timer;
    private FilterField? _field;
    private int _ticks;
    private string _filter = "";
    private string? _looked;
    private string _dealt = "";

    [Parameter]
    public string Starts { get; set; } = Empty;

    [Parameter]
    public int AnswersAfter { get; set; }

    protected override void OnInitialized() => _filter = Starts;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var hasAMap = Starts == WithAMap;
        builder.AddContent(0, Draw.Box("div style=height:9rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Holds("heard", string.Join(" | ", _heard)), Holds("runs", string.Join(" | ", _runs)), Holds("looked", _looked ?? "nothing"), Holds("dealt", _dealt))));
        builder.AddContent(1, Draw.Part<Button>(("id", "deal"), ("OnClick", EventCallback.Factory.Create(this, DealAsync)), ("ChildContent", Draw.Words("Deal"))));
        builder.OpenElement(2, "input");
        builder.AddAttribute(2, "id", "put");
        builder.AddAttribute(2, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, put => _filter = $"{put.Value}"));
        builder.CloseElement();
        builder.OpenComponent<FilterField>(3);
        foreach (var (setting, value) in Settings(hasAMap)) builder.AddComponentParameter(4, setting, value);
        builder.AddComponentReferenceCapture(5, field => _field = (FilterField)field);
        builder.CloseComponent();
        if (hasAMap) builder.AddContent(6, Map("map", slim: false));
        builder.AddContent(7, Draw.Part<Dialog>(("Id", "guide"), ("Title", "How to filter"), ("ChildContent", Draw.Part<FilterField>(("id", "play"), ("Label", "Try a filter"), ("InFlow", true), ("Value", S20), ("Ask", Ask)))));
        builder.AddMarkupContent(8, """<button id="after">After</button><div style="height:3000px"></div>""");
    }

    private Func<FilterQuestion, CancellationToken, Task<FilterHelp>> Ask => AnswersAfter == 0 ? SampleHelp.AnswerAsync : async (question, token) =>
    {
        await Task.Delay(AnswersAfter, token);
        return await SampleHelp.AnswerAsync(question, token);
    };

    private IEnumerable<(string Setting, object? Value)> Settings(bool hasAMap)
    {
        yield return ("id", "field");
        yield return ("Label", "Filter charts");
        yield return ("Value", _filter);
        yield return ("Ask", Ask);
        yield return ("Bare", hasAMap);
        yield return ("Guide", "guide");
        yield return ("ValueChanged", EventCallback.Factory.Create<string>(this, Hear));
        yield return ("OnRun", EventCallback.Factory.Create<FilterRun>(this, run => _runs.Add($"{run.By} {run.Text} {run.Count}")));
        if (!hasAMap) yield break;
        yield return ("OnLook", EventCallback.Factory.Create<string?>(this, filter => _looked = filter));
        yield return ("Along", Map("along", slim: true));
    }

    private RenderFragment Map(string id, bool slim) => Draw.Part<LevelMap>(("id", id), ("Mix", MixEnum.Phoenix2), ("Folders", SampleHelp.LeftBy(_looked ?? _filter)), ("Lit", SampleHelp.LevelsIn(_looked ?? _filter)), ("Slim", slim), ("Peeking", _looked != null),
        ("LitChanged", EventCallback.Factory.Create<IReadOnlySet<Folder>>(this, levels => _filter = SampleHelp.For(levels))));

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id} style=margin:0;white-space:pre-wrap", Draw.Words(holds));

    private void Hear(string filter)
    {
        _heard.Add(filter);
        _filter = filter;
    }

    private async Task DealAsync() => _dealt = await _field!.RunAsync() ? $"Dealt {_filter}" : "Nothing dealt";

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
