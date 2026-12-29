using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Levels : ComponentBase, IDisposable
{
    public const string Usual = "";
    public const string Suggested = "suggested";
    public const string NoneAskedFor = "none asked for";
    public const string Slim = "slim";
    public const string Groups = "groups";
    public const string Arcade = "arcade";
    public const string Stubborn = "stubborn";
    public const string Few = "few";

    private const int AsManyAsAnOldMixHas = 20;

    private readonly List<string> _heard = [];

    private Timer? _timer;
    private int _ticks;
    private int _drawn;
    private int _cards;
    private bool _isSlim;
    private bool _isSuggested;
    private bool _isArcadeOnly;
    private IReadOnlySet<Folder> _lit = new HashSet<Folder>();
    private CardSpread _spread;
    private IReadOnlyDictionary<Folder, int> _odds = new Dictionary<Folder, int>();

    [Parameter]
    public string Look { get; set; } = Usual;

    protected override void OnInitialized() => (_lit, _isSuggested, _isSlim, _isArcadeOnly) = (Look switch
    {
        NoneAskedFor or Few => new HashSet<Folder>(),
        Groups => SampleLevels.D(21, 23),
        Suggested or Slim => SampleLevels.S(15, 18),
        _ => SampleLevels.S(15, 18).And(SampleLevels.D(21, 21))
    }, Look == Suggested, Look == Slim, Look == Arcade);

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:7rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Holds("heard", string.Join(" | ", _heard)), Holds("drawn", _drawn), Holds("cards", _cards), Holds("spread", _spread))));
        builder.AddContent(1, Draw.Part<LevelMap>(("id", "map"), ("Mix", MixEnum.Phoenix2), ("Folders", _isArcadeOnly ? SampleLevels.ArcadeOnly() : Look == Few ? SampleLevels.Of(MixEnum.Phoenix2).Take(AsManyAsAnOldMixHas).ToArray() : SampleLevels.Of(MixEnum.Phoenix2)), ("Lit", _lit), ("Suggested", _isSuggested), ("Slim", _isSlim),
            ("Spread", _spread), ("Odds", _odds), ("LeftOutBy", _isArcadeOnly ? "Arcade only" : null), ("Others", Look == Groups ? new LevelGroup[] { new(SampleLevels.S(23, 26), 1), new(SampleLevels.S(18, 22), 4) } : []),
            ("LitChanged", EventCallback.Factory.Create<IReadOnlySet<Folder>>(this, Hear)), ("SpreadChanged", EventCallback.Factory.Create<CardSpread>(this, spread => _spread = spread)), ("OddsChanged", EventCallback.Factory.Create<IReadOnlyDictionary<Folder, int>>(this, odds => _odds = odds)),
            ("OnNumber", EventCallback.Factory.Create<int>(this, cards => _cards = cards)), ("OnEnter", EventCallback.Factory.Create(this, () => _drawn++)), ("OnWhole", EventCallback.Factory.Create(this, () => _isSlim = false))));
        builder.AddContent(2, Press("draw", "Draw", () => _drawn++));
        builder.AddContent(3, Press("elsewhere", "Another filter", () => (_lit, _isArcadeOnly) = (SampleLevels.D(2, 6), true)));
        builder.AddMarkupContent(4, """<button id="after">After</button><div style="height:3000px"></div>""");
    }

    private void Hear(IReadOnlySet<Folder> lit)
    {
        _heard.Add(string.Join(' ', lit.OrderBy(folder => folder.Type).ThenBy(folder => folder.Level)));
        if (Look != Stubborn) (_lit, _isSuggested) = (lit, false);
    }

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id} style=margin:0", Draw.Words(holds));

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
