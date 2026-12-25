using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Lines : ComponentBase, IDisposable
{
    public const string Secret = "piu_example_not_a_key";

    private static readonly DateTimeOffset Played = DateTimeOffset.UtcNow.AddHours(-3).AddMinutes(-1);

    private Timer? _timer;
    private int _ticks;
    private int _asked;
    private int _total = 17701;
    private bool _longer;
    private string _folder = "S21";
    private string _fetched = "";
    private DateTimeOffset _at = Played;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:3rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("b id=asked", Draw.Words($"asked {_asked}")))));
        builder.AddContent(1, Draw.Part<Notice>(("RememberAs", "Lab__News"), ("id", "news"), ("ChildContent", Draw.Words("It has its own page now."))));
        builder.AddContent(2, Draw.Part<Notice>(("RememberAs", "Lab__MoreNews"), ("id", "more-news"), ("ChildContent", Draw.Words("And so has this."))));
        builder.AddContent(3, Draw.Part<Fold>(("Title", "Recent imports"), ("RememberAs", "Lab__Imports"), ("id", "imports"), ("ChildContent", Draw.Words($"tick {_ticks}")), ("OnOpened", Does(() => _asked++))));
        builder.AddContent(4, Draw.Part<Fold>(("Title", "What gets imported"), ("RememberAs", "Lab__What"), ("id", "what"), ("Open", true), ("ChildContent", Draw.Words("Your new scores."))));
        foreach (var question in new[] { "who", "where" })
            builder.AddContent(5, Draw.Part<Fold>(("Title", $"The {question}"), ("RememberAs", $"Lab__{question}"), ("OneOpen", "questions"), ("id", question), ("ChildContent", Draw.Words(question))));

        builder.AddContent(6, Draw.Box("p", Draw.Part<Time>(("At", _at), ("id", "played"))));
        builder.AddContent(7, Press("another", "Another one", () => _at = Played.AddHours(-2)));
        builder.AddContent(8, Draw.Part<HeroNumber>(("Label", "PUMBILITY"), ("Value", FormattableString.Invariant($"{_total:N0}.55")), ("id", "total")));
        builder.AddContent(9, Press("import", "Import scores", () => _total += 1036));
        builder.AddContent(10, Draw.Part<CodeBlock>(("Label", "Your token"), ("Text", Secret), ("Secret", true), ("id", "token")));
        builder.AddContent(11, Draw.Part<FactRows>(("Items", new Fact[] { new(_longer ? "The number of your tool" : "Tool ID", "7c41e0aa") { Copy = "7c41e0aa" } }), ("id", "facts")));
        builder.AddContent(12, Draw.Part<SectionHead>(("Title", "The session"), ("Number", _longer ? "1204" : "1"), ("id", "head")));
        builder.AddContent(13, Press("longer", "Longer words", () => _longer = true));
        builder.AddContent(14, Draw.Part<Fold>(("Title", $"{_folder} Hard"), ("RememberAs", $"Lab__{_folder}__Hard"), ("Open", true), ("id", "group"), ("OnOpened", Does(() => _fetched = _folder)), ("ChildContent", Draw.Words($"The charts of {_fetched}"))));
        builder.AddContent(15, Draw.Part<Notice>(("RememberAs", $"Lab__{_folder}__News"), ("id", "folder-news"), ("ChildContent", Draw.Words($"{_folder} has a new chart."))));
        builder.AddContent(16, Press("other-folder", "The other folder", () => _folder = _folder == "S21" ? "S22" : "S21"));
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private RenderFragment Press(string id, string words, Action what) => Draw.Part<Button>(("OnClick", Does(what)), ("id", id), ("ChildContent", Draw.Words(words)));

    private EventCallback Does(Action what) => EventCallback.Factory.Create(this, what);
}
