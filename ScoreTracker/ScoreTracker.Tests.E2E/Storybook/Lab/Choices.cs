using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Choices : LabPart
{
    public const string Failed = "That didn’t save.";

    private static readonly string[] Periods = ["Daily", "Weekly", "Monthly"];
    private static readonly string[] Types = ["Arcade", "Short cut", "Full song", "Remix"];

    private readonly Dictionary<string, object?> _holds = new()
    {
        ["taken"] = "Daily", ["refused"] = "Daily", ["chips"] = Set("Arcade"), ["last"] = Set("Arcade", "Remix"), ["switch"] = false, ["broken"] = false, ["tab"] = "scores", ["kept"] = "scores", ["row"] = "Daily",
        ["list"] = "Daily", ["shut"] = "Daily", ["inline"] = "Daily", ["span"] = new NumberSpan(20, 60), ["fixed"] = new NumberSpan(20, 60), ["mix"] = MixEnum.Phoenix2, ["reasoned"] = "Daily",
        ["folder"] = new Folder(ChartType.Single, 20), ["folders"] = new Folder[] { new(ChartType.Single, 21), new(ChartType.Single, 22) }, ["in-list"] = "Daily", ["in-last"] = Set("Remix"), ["in-mix"] = MixEnum.Phoenix2,
        ["bar"] = Set("Not passed"), ["wires"] = Set("wire")
    };

    private readonly Dictionary<string, SaveState> _saved = new() { ["row"] = SaveState.None, ["folder"] = SaveState.None, ["folders"] = SaveState.None };
    private readonly Dictionary<string, int> _tries = [];

    private bool _isWrong;
    private int _comments;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:12rem;overflow:hidden", Draw.All([Drawn, .. _holds.Select(each => Draw.Box($"p id={each.Key}-holds style=margin:0", Draw.Words(Written(each.Value))))])));
        builder.AddContent(1, One("taken", Segments("taken", picked => _holds["taken"] = picked)));
        builder.AddContent(2, One("refused", Segments("refused", _ => _isWrong = true, ("Error", _isWrong ? Failed : null))));
        builder.AddContent(6, One("chips", Chips("chips", picked => _holds["chips"] = picked, ("AllAndNone", true))));
        builder.AddContent(8, One("last", Chips("last", picked => _holds["last"] = picked, ("OneStays", true), ("All", "All 4"), ("Note", "A draw needs one."))));
        builder.AddContent(10, One("switch", Flip("switch", on => _holds["switch"] = on)));
        builder.AddContent(11, One("broken", Flip("broken", _ => _isWrong = true, ("Error", _isWrong ? Failed : null))));
        builder.AddContent(14, One("tab", Parts("tab", key => _holds["tab"] = key)));
        builder.AddContent(15, One("kept", Parts("kept", _ => { })));
        builder.AddContent(16, One("row", Draw.Part<SettingRow>(("Label", "Record broken scores"), ("Saved", _saved["row"]), ("ChildContent", Segments("row", picked => SaveAsync("row", picked), ("Label", ""))))));
        builder.AddContent(19, One("list", List("list", picked => _holds["list"] = picked)));
        builder.AddContent(20, One("shut", List("shut", _ => _isWrong = true, ("Error", _isWrong ? Failed : null))));
        builder.AddContent(27, One("inline", List("inline", picked => _holds["inline"] = picked, ("Inline", true))));
        builder.AddContent(21, One("span", Slide("span", span => _holds["span"] = span)));
        builder.AddContent(22, One("fixed", Slide("fixed", _ => { })));
        builder.AddContent(23, One("mix", Mix("mix", ScoreTracker.Components.Mixes.All, mix => _holds["mix"] = mix)));
        builder.AddContent(4, One("bar", Draw.Part<ListBar>(("CountWords", "60 charts"), ("Filters", (_holds["bar"] is IReadOnlySet<string> { Count: 0 } ? [] : new[] { new AppliedFilter("Not passed") { Off = EventCallback.Factory.Create(this, () => _holds["bar"] = Set()) } })))));
        builder.AddContent(5, One("wires", Draw.Part<LineBoard>(("Label", "Who reads"), ("OnSwitch", EventCallback.Factory.Create<SwitchedLines>(this, lines => _holds["wires"] = lines.On ? Set("wire") : Set())), ("Hub", Draw.Part<LineStart>(("Id", "all"), ("Kind", LineKind.Shared), ("Name", "Everything"))),
            ("ChildContent", Draw.Box("ul class=piu-list", Draw.Part<ListRow>(("Title", "wire"), ("Lead", Draw.Part<LineEnd>(("Id", "wire"), ("From", "all"), ("Kind", LineKind.Shared), ("Label", "wire can read"), ("Off", _holds["wires"] is IReadOnlySet<string> { Count: 0 }), ("ChildContent", Draw.Part<Monogram>(("Name", "wire")))))))))));
        builder.AddMarkupContent(26, "<button id=\"after\">After</button>");
        builder.AddContent(34, Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, () => _comments = _comments * 1000 + 234)), ("id", "count"), ("ChildContent", Draw.Words("Count the comments"))));
        builder.AddContent(29, One("reasoned", Segments("reasoned", picked => _holds["reasoned"] = picked, ("Items", WithoutMonthlyOnceWeekly))));
        builder.AddContent(30, One("folder", InARow("folder", Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Value", _holds["folder"]), ("ValueChanged", EventCallback.Factory.Create<Folder>(this, folder => SaveAsync("folder", folder)))))));
        builder.AddContent(31, One("folders", InARow("folders", Draw.Part<FolderPicker>(("Mix", MixEnum.Phoenix2), ("Values", _holds["folders"]), ("ValuesChanged", EventCallback.Factory.Create<IReadOnlyList<Folder>>(this, folders => SaveAsync("folders", folders)))))));
        builder.AddContent(32, Draw.Part<Button>(("Opens", "asks"), ("id", "open-asks"), ("ChildContent", Draw.Words("Filters"))));
        builder.AddContent(33, Draw.Part<Dialog>(("Id", "asks"), ("Title", "Filters"), ("Closes", CloseRule.AskFirst), ("Ask", "Discard these filters?"), ("ChildContent", Draw.All(
            One("in-last", Chips("in-last", picked => _holds["in-last"] = picked, ("OneStays", true))),
            One("in-list", List("in-list", picked => _holds["in-list"] = picked, ("Items", Periods.Select(period => new Choice<string>(period, period) { Note = $"{period} boards" }).ToArray()))),
            One("in-mix", Mix("in-mix", ScoreTracker.Components.Mixes.All, mix => _holds["in-mix"] = mix))))));
    }

    private Choice<string>[] WithoutMonthlyOnceWeekly => Periods.Select(period => Equals(_holds["reasoned"], "Weekly") && period == "Monthly" ? new Choice<string>(period, period) { Disabled = true, Why = "Not with Weekly" } : new Choice<string>(period, period)).ToArray();

    private static HashSet<string> Set(params string[] picked) => [.. picked];

    private static Choice<string>[] Named(string[] names) => names.Select(name => new Choice<string>(name, name)).ToArray();

    private static string Written(object? value) => value switch { IEnumerable<string> many => string.Join(", ", many.Order()), IEnumerable<Folder> many => string.Join(", ", many.OrderBy(folder => folder.Level)), NumberSpan span => $"{span.From} to {span.To}", _ => $"{value}" };

    private static RenderFragment One(string id, RenderFragment part) => Draw.Box($"div id={id} style=padding:.5rem;min-height:4rem", part);

    private RenderFragment InARow(string name, RenderFragment control) => Draw.Part<SettingRow>(("Label", name), ("Saved", _saved[name]), ("Wide", true), ("ChildContent", control));

    private RenderFragment Segments(string name, Action<string> hear, params (string, object?)[] more) => Segments(name, Quickly(hear), more);

    private RenderFragment Segments(string name, Func<string, Task> hear, params (string, object?)[] more) =>
        Draw.Part<Segmented<string>>([("Label", name), ("Items", Named(Periods)), ("Value", _holds[name]), ("ValueChanged", EventCallback.Factory.Create(this, hear)), .. more]);

    private RenderFragment Chips(string name, Action<IReadOnlySet<string>> hear, params (string, object?)[] more) =>
        Draw.Part<ChoiceChips<string>>([("Label", name), ("Items", Named(Types)), ("Values", _holds[name]), ("ValuesChanged", Hears(hear)), .. more]);

    private RenderFragment List(string name, Action<string> hear, params (string, object?)[] more) =>
        Draw.Part<Select<string>>([("Label", name), ("Items", Named(Periods)), ("Value", _holds[name]), ("ValueChanged", Hears(hear)), .. more]);

    private RenderFragment Slide(string name, Action<NumberSpan> hear) => Draw.Part<RangeSlider>(("Label", name), ("Min", 0.0), ("Max", 100.0), ("Step", 5.0), ("Value", _holds[name]), ("ValueChanged", Hears(hear)));

    private RenderFragment Mix(string name, IReadOnlyList<MixEnum> mixes, Action<MixEnum?> hear) => Draw.Part<MixPicker>(("Label", name), ("Mixes", mixes), ("Value", (MixEnum?)_holds[name]), ("ValueChanged", Hears<MixEnum?>(mix => hear(mix))));

    private RenderFragment Flip(string name, Action<bool> hear, params (string, object?)[] more) => Flip(name, Quickly(hear), more);

    private RenderFragment Flip(string name, Func<bool, Task> hear, params (string, object?)[] more) =>
        Draw.Part<Switch>([("Label", name), ("Value", _holds[name]), ("ValueChanged", EventCallback.Factory.Create(this, hear)), .. more]);

    private RenderFragment Parts(string name, Action<string> hear) => Draw.Part<Tabs>(("Label", name), ("Items", new TabItem[] { new("Scores", "scores"), new("Comments", "comments") { Counting = _comments == 0, Count = _comments }, new("Stats", "stats") }),
        ("Value", _holds[name]), ("ValueChanged", Hears(hear)), ("ChildContent", (RenderFragment<string>)(part => Draw.Html($"<p>The {part}</p><input id=\"{name}-{part}\" aria-label=\"{part}\" />"))));

    private EventCallback<T> Hears<T>(Action<T> hear) => EventCallback.Factory.Create(this, hear);

    private static Func<T, Task> Quickly<T>(Action<T> hear) => value =>
    {
        hear(value);
        return Task.CompletedTask;
    };

    private async Task SaveAsync(string row, object to)
    {
        var was = _holds[row];
        (_holds[row], _saved[row]) = (to, SaveState.Saving);
        await AnswerAsync();
        _tries[row] = _tries.GetValueOrDefault(row) + 1;
        if (_tries[row] == 1) (_holds[row], _saved[row]) = (was, SaveState.Failed);
        else _saved[row] = SaveState.Saved;
    }
}
