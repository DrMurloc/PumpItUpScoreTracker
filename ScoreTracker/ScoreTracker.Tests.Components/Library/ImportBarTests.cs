using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ImportBarTests : ComponentTestBase
{
    [Fact]
    public async Task ItIsWordsOneButtonAndTheWayToTheOptions()
    {
        var pressed = 0;
        var bar = Bar(p => p.Add(b => b.OnImport, () => { pressed++; }));

        Assert.Equal("Last import Tue 24 Nov", bar.Find(".words > b").TextContent);
        Assert.Equal("17 scores. Import options", bar.Find(".words > small").TextContent);
        Assert.Empty(bar.FindAll(".track, [role=status], .piu-importbar > svg"));
        await bar.Find("button").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, pressed);
    }

    [Fact]
    public async Task WhileItIsBusyTheButtonSaysSoAndTakesNoPress()
    {
        var pressed = 0;
        var bar = Bar(p => p.Add(b => b.OnImport, () => { pressed++; }).Add(b => b.Busy, true).Add(b => b.Button, "Importing"));

        var button = bar.Find("button");
        await button.ClickAsync(new MouseEventArgs());

        Assert.Equal(("Importing", "true", false, 0), (button.TextContent, button.GetAttribute("aria-busy"), button.HasAttribute("disabled"), pressed));
    }

    [Fact]
    public async Task WithoutAConnectionToImportWithItsButtonIsOff()
    {
        var pressed = 0;
        var bar = Bar(p => p.Add(b => b.OnImport, () => { pressed++; }).Add(b => b.Disabled, true));

        await bar.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal((true, 0), (bar.Find("button").HasAttribute("disabled"), pressed));
    }

    [Fact]
    public void TheThinBarShowsHowFarItGotOnlyOnceThatIsKnown()
    {
        var bar = Bar(p => p.Add(b => b.Busy, true).Add(b => b.Title, "Reading page 3"));
        Assert.True(bar.Find(".track").HasAttribute("data-open"));
        Assert.Empty(bar.FindAll("[role=progressbar]"));

        bar.SetParametersAndRender(p => p.Add(b => b.Title, "20 of 35 saved").Add(b => b.Part, 20 / 35d));

        var progress = bar.Find(".track[role=progressbar]");
        Assert.Equal(("20 of 35 saved", "57", false), (progress.GetAttribute("aria-label"), progress.GetAttribute("aria-valuenow"), progress.HasAttribute("data-open")));
        Assert.Equal("--part:0.571", progress.QuerySelector("i")!.GetAttribute("style"));
    }

    [Theory]
    [InlineData(Tone.Info, "info")]
    [InlineData(Tone.Good, "ok")]
    [InlineData(Tone.Caution, "warn")]
    [InlineData(Tone.Danger, "danger")]
    public void AnEndThatNeedsSayingHasAToneAnIconAndIsReadAloud(Tone tone, string mark)
    {
        var bar = Bar(p => p.Add(b => b.Tone, tone).Add(b => b.Title, "The last import was cut short"));

        Assert.Equal(mark, bar.Find(".piu-importbar").GetAttribute("data-tone"));
        Assert.Single(bar.FindAll(".piu-importbar > svg"));
        Assert.Equal("The last import was cut short", bar.Find("[role=status]").TextContent);
    }

    private IRenderedComponent<ImportBar> Bar(Action<ComponentParameterCollectionBuilder<ImportBar>> more)
    {
        var bar = RenderComponent<ImportBar>(p => p.Add(b => b.Title, "Last import Tue 24 Nov").Add(b => b.Note, "17 scores.").Add(b => b.Button, "Import").AddChildContent<TextLink>(link => link.Add(l => l.Href, "#").AddChildContent("Import options")));
        bar.SetParametersAndRender(more);
        return bar;
    }
}
