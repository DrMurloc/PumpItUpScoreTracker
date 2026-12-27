using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Maps : ComponentBase, IDisposable
{
    public const string Stranger = "<img src=x onerror=window.strangers=1>";

    private const string WiresThePartsTogether = """
        <script>
          document.addEventListener('DOMContentLoaded', () => {
            const numbers = JSON.parse(document.getElementById('numbers').textContent), stats = document.getElementById('stats'), days = document.getElementById('days'), map = document.getElementById('map');
            let stat = 'Played', ago = null; const light = () => { const all = numbers[`${stat} ${ago ?? 'now'}`]; if (all) PIU.lights.places(map, all, stat !== 'Played', ago !== null); };
            stats.addEventListener('lightpicked', e => { stat = e.detail.to; light(); }); days.addEventListener('dayshown', e => { ago = e.detail.to; light(); });
            window.heard = []; map.addEventListener('lightpicked', e => heard.push([e.detail.inside, e.detail.to]));
          });
        </script>
        """;

    private static readonly SampleStat[] Stats = [SampleStat.Played, SampleStat.Titles, SampleStat.Pumbility];

    private Timer? _timer;
    private int _ticks;
    private string? _inside;
    private string? _picked;
    private string? _home;

    [Parameter]
    public bool IsLive { get; set; }

    [Parameter]
    public IReadOnlyList<LightPlace>? Places { get; set; }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && IsLive) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (IsLive)
        {
            builder.AddContent(0, Draw.Box("div style=height:5rem;overflow:hidden", Draw.All(Draw.Box("b id=ticks", Draw.Words(_ticks)), Holds("inside", _inside), Holds("picked", _picked), Holds("home", _home))));
            builder.AddContent(1, Draw.Part<LightMap>([.. Settings(_home), ("Inside", _inside), ("InsideChanged", Hears(inside => _inside = inside)), ("Value", _picked), ("ValueChanged", Hears(picked => _picked = picked)), ("You", _home),
                ("Waiting", _home == null ? new WaitingLight("Set your country", "homes") : null)]));
            builder.AddContent(2, Draw.Part<Dialog>(("Id", "homes"), ("Title", "Set your country"), ("ChildContent", Draw.All(Lives("ca", "Canada"), Lives("us-or", "Oregon")))));
            return;
        }

        builder.AddContent(3, Draw.Part<StatPicks<SampleStat>>(("id", "stats"), ("Label", "stats"), ("Items", SampleMap.On(null).Where(item => Stats.Contains(item.Value)).ToArray())));
        builder.AddContent(4, Draw.Part<LightMap>([.. Settings("us-wa"), ("You", "us-wa"), ("Waiting", new WaitingLight("Set your state", "homes") { AlsoInside = "us" })]));
        builder.AddContent(5, Draw.Part<DayBars>(("id", "days"), ("Days", SampleMap.Days(SampleStat.Played)), ("Today", SampleLights.Today)));
        builder.AddContent(6, Draw.Part<LightDisc>(("id", "disc"), ("Lights", 4), ("Size", 60)));
        builder.AddContent(7, Draw.Part<PlayerFace>(("id", "face"), ("Player", SamplePlayers.Padawan)));
        builder.AddMarkupContent(8, $"""<script type="application/json" id="numbers">{JsonSerializer.Serialize(Numbers)}</script>{WiresThePartsTogether}""");
    }

    private static Dictionary<string, object[]> Numbers => Stats.SelectMany(stat => new int?[] { null, 0, 14 }.Select(ago => (stat, ago))).ToDictionary(each => $"{each.stat} {each.ago?.ToString() ?? "now"}", each =>
        SampleMap.Places(each.stat, each.ago).SelectMany(place => place.Inside.Prepend(place)).Concat<LightGroup>(SampleMap.Around(each.stat, each.ago).OrderByDescending(one => one.Bright + one.Lit)).Append(SampleMap.Everywhere(each.stat, each.ago))
            .Select(one => (object)new { of = one.Key, figure = one.Figure, words = one.Said, bright = one.Bright, lit = one.Lit }).ToArray());

    private (string, object?)[] Settings(string? home) =>
    [
        ("id", "map"), ("Label", "Where people play"), ("Places", Places ?? SampleMap.Places(home: home)), ("World", SampleMap.Everybody), ("Legend", SampleMap.Legend),
        ("Communities", SampleMap.Communities.Append(new LightCommunity(Stranger, Stranger) { About = "1 member", Said = "nobody played", Lights = 1, Homes = new Dictionary<string, int> { ["pe"] = 1 }, From = $"{{0}} from {Stranger}" }).ToArray())
    ];

    private static RenderFragment Holds(string id, string? holds) => Draw.Box($"p id={id}-holds style=margin:0", Draw.Words(holds ?? "nothing"));

    private RenderFragment Lives(string key, string name) => Draw.Part<Button>(("id", $"lives-{key}"), ("ClosesDialog", true), ("OnClick", EventCallback.Factory.Create(this, () => _home = key)), ("ChildContent", Draw.Words(name)));

    private EventCallback<string?> Hears(Action<string?> hear) => EventCallback.Factory.Create(this, hear);

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
