using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Web.Components.ChartDetails;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DetailsWords : ComponentBase
{
    private static readonly string[] FiveTabs = ["Scores", "Comments", "Steps", "Stats", "History"];

    [Inject]
    private IStringLocalizer L { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Draw.Box("div style=margin:-1rem;--in:1rem", Draw.All(
        Draw.Part<ChartDetailsStyles>(),
        Draw.Box("div class=cd-song", Draw.Part<SongLine>(("Bars", SampleSongLines.NineteenFifty), ("Length", SampleSongLines.NineteenFiftyLasts), ("Hardest", SampleSongLines.AnchorRun), ("Runs", SampleSongLines.WhereItIsHardest), ("EndHere", 14), ("YouEndedAt", 113d))),
        Draw.Box("div class=cd-about", Draw.Part<Tabs>(("Label", "1950"), ("Items", FiveTabs.Select(tab => new TabItem(L[tab], tab)).ToArray()), ("Value", FiveTabs[0]))))));
}
