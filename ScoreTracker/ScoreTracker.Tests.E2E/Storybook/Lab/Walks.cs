using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Walks : LabPart
{
    private static readonly Song[] Songs = [SampleCharts.Odin.Song, SampleCharts.Altale.Song, SampleCharts.Infinity.Song, SampleCharts.Paradoxx.Song];

    private int _at;
    private string _word = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Drawn);
        builder.AddContent(1, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Open"))));
        builder.AddContent(2, Draw.Part<Dialog>(("Id", "chart"), ("Title", $"{Songs[_at].Name}"), ("Flush", true), ("Closes", CloseRule.AskFirst), ("Ask", "Discard this comment?"), ("data-cd", ""),
            ("Heading", Draw.Box("h2 class=piu-h2 tabindex=-1", Draw.Words(Songs[_at].Name))),
            ("ChildContent", OfThisChart("cd-lead", 700 + 90 * _at, Draw.Words("The video"))),
            ("Beside", OfThisChart("cd-about", 1_800, Draw.All(
                Draw.Html("""<div class="piu-tabs" role="tablist"><button type="button" role="tab" aria-selected="false">Scores</button><button type="button" role="tab" aria-selected="true" id="stats">Stats</button></div>"""),
                Draw.Part<TextField>(("Label", "Comment"), ("id", "comment"), ("Value", _word), ("ValueChanged", EventCallback.Factory.Create<string>(this, word => _word = word))),
                Draw.Part<Menu>(("Label", "More"), ("ChildContent", Draw.Part<MenuItem>(("ChildContent", Draw.Words("Kugutsu")))))))),
            ("Foot", Draw.All(Leads(ChartWay.Previous, -1), Leads(ChartWay.Next, 1)))));
    }

    private RenderFragment OfThisChart(string name, int high, RenderFragment inside) => builder =>
    {
        builder.OpenElement(0, "div");
        builder.SetKey(_at);
        builder.AddAttribute(1, "class", name);
        builder.AddAttribute(2, "style", $"height:{high}px");
        builder.AddContent(3, inside);
        builder.CloseElement();
    };

    private RenderFragment Leads(ChartWay way, int by) => Draw.Part<NextChart>(("Way", way), ("Song", Songs.ElementAtOrDefault(_at + by)), ("OnClick", EventCallback.Factory.Create(this, () => _at += by)), ("data-leaves", ""));
}
