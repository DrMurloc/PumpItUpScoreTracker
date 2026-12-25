using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Marks : ComponentBase, IDisposable
{
    private static readonly (ChartType Type, int Level, ScoreEntry Score, string Grade, string Title, string Letter)[] Plays =
    [
        (ChartType.Single, 21, new ScoreEntry(991_013, PhoenixPlate.UltimateGame), "SSS", "DIAMOND LV.1", "A"),
        (ChartType.Double, 22, new ScoreEntry(921_390, PhoenixPlate.FairGame), "AA", "DIAMOND LV.2", "B"),
        (ChartType.Single, 23, new ScoreEntry(994_120, PhoenixPlate.UltimateGame), "SSS", "DIAMOND LV.3", "C")
    ];

    private Timer? _timer;
    private int _ticks;
    private int _at;
    private bool _longer;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var play = Plays[_at];
        var name = _at == 1 ? "B with many more words in it" : play.Letter;
        var song = SampleCharts.Odin.Song with { Name = $"{name} song", ImagePath = new Uri($"https://piu.test/song-{play.Letter}.png") };
        var player = new PlayerCard($"{name} PLAYER") { Picture = $"https://piu.test/face-{play.Letter}.png" };

        builder.AddContent(0, Draw.Box("div style=height:2rem;overflow:hidden", Draw.Box("b id=ticks", Draw.Words(_ticks))));
        builder.AddContent(1, Press("next", "The next one", () => _at = (_at + 1) % Plays.Length));
        builder.AddContent(2, Press("longer", "Longer words", () => _longer = true));
        builder.AddContent(3, Draw.Box("div id=marks", Draw.All(
            Before(Draw.Part<DifficultyBubble>(("Type", play.Type), ("Level", play.Level), ("Mix", MixEnum.Phoenix2))),
            Before(Draw.Part<Jacket>(("Song", song), ("Size", ArtSize.Row))),
            Before(Draw.Part<Score>(("Value", play.Score), ("Mix", MixEnum.Phoenix2))),
            Before(Draw.Part<GameArt>(("Art", ArtKind.Grade), ("Name", play.Grade), ("Mix", MixEnum.Phoenix2))),
            Before(Draw.Part<PlayerFace>(("Player", player))),
            Before(Draw.Part<TitleBadge>(("Name", play.Title), ("Mix", MixEnum.Phoenix2))))));
        builder.AddContent(4, Draw.Part<PlayMarks>(("Items", new[]
        {
            new PlayMark(PlayMarkKind.Top50, "6th", "In your PUMBILITY top 50"),
            new PlayMark(PlayMarkKind.First, _longer ? "1st in the S26 folder" : "1st", _longer ? "One of your first passes in this folder" : "First")
        }), ("id", "earned")));
        builder.AddContent(5, Draw.Box("div id=names", Draw.All(
            Draw.Box("p", Draw.Part<ChartName>(("Chart", SampleCharts.Odin with { Song = song }), ("Mix", MixEnum.Phoenix2), ("Note", $"by {name}"))),
            Draw.Box("p", Draw.Part<PlayerName>(("Player", player), ("Mark", PlayerMark.Rival), ("Note", $"also {name}"))))));
    }

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }

    private static RenderFragment Before(RenderFragment mark) => Draw.Box("p", Draw.All(mark, Draw.Html(" <b>and more</b>")));

    private RenderFragment Press(string id, string words, Action what) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, what)), ("id", id), ("ChildContent", Draw.Words(words)));
}
