using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ListRowTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void TheWholeRowIsItsLinkAndItsButtonsStandBesideThat()
    {
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "Bay Area Pump").Add(r => r.Note, "42 members").Add(r => r.Href, "/Community")
            .Add(r => r.TagWords, "Creator").Add(r => r.End, "<i>3 h ago</i>").Add(r => r.Actions, "<button>Settings</button>").Add(r => r.Under, "<b>41 of 214</b>"));

        Assert.Equal(("/Community", "Bay Area Pump"), (row.Find("li.piu-listrow a.title").GetAttribute("href"), row.Find("a.title").TextContent));
        Assert.Equal("42 members", row.Find(".words > .note").TextContent);
        Assert.Equal(["Creator", "3 h ago"], row.Find(".end").Children.Select(e => e.TextContent));
        Assert.Equal("Settings", row.Find(".line > .acts > button").TextContent);
        Assert.Equal("41 of 214", row.Find("li > .under").TextContent);
        Assert.NotNull(row.Find("li").GetAttribute("data-press"));
        Assert.Single(row.FindAll(".go > svg"));
    }

    [Fact]
    public void OneThatGoesNowhereIsPlainWords()
    {
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "Discord").Add(r => r.Note, "Connected"));

        Assert.Equal("span", row.Find(".title").LocalName);
        Assert.Empty(row.FindAll(".go, .lead, .end, .acts, .under, button, a"));
        Assert.Null(row.Find("li").GetAttribute("data-press"));
    }

    [Theory]
    [InlineData(null, null, 1)]
    [InlineData(false, "false", 0)]
    [InlineData(true, "true", 1)]
    public async Task OneThatIsPressedSaysWhetherItIsPickedOnlyWhereOnePicks(bool? picked, string? says, int signs)
    {
        var pressed = 0;
        var row = RenderComponent<ListRow>(p =>
        {
            p.Add(r => r.Title, "Friday bracket").Add(r => r.OnClick, EventCallback.Factory.Create(this, () => pressed++));
            if (picked is { } is_) p.Add(r => r.Picked, is_);
        });

        await row.Find("button.title").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, pressed);
        Assert.Equal((says, picked == true), (row.Find("button.title").GetAttribute("aria-pressed"), row.Find("li").HasAttribute("data-picked")));
        Assert.Equal(signs, row.FindAll(".go").Count);
    }

    [Fact]
    public async Task WhileItWorksItTakesNoSecondPress()
    {
        var pressed = 0;
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "Friday bracket").Add(r => r.Busy, true).Add(r => r.OnClick, EventCallback.Factory.Create(this, () => pressed++)));

        await row.Find("button.title").ClickAsync(new MouseEventArgs());

        Assert.Equal(0, pressed);
        Assert.Equal("true", row.Find("li").GetAttribute("aria-busy"));
        Assert.Single(row.FindAll(".go > .piu-pad"));
    }

    [Fact]
    public async Task OneThatOpensInItsPlaceTurnsItsArrowAndKeepsWhatIsFoldedAwayFromReaders()
    {
        var pressed = 0;
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "Step Stats").Add(r => r.Aside, "by Kiri").Add(r => r.IsOpen, false).Add(r => r.Under, "<b>What it gets</b>")
            .Add(r => r.OnClick, EventCallback.Factory.Create(this, () => pressed++)));
        Assert.Equal(("Step Stats by Kiri", "false"), (row.Find("button.title").TextContent, row.Find("button.title").GetAttribute("aria-expanded")));
        Assert.Equal(("shut", true), (row.Find("li").GetAttribute("data-unfolds"), row.Find(".under > .fold").HasAttribute("inert")));

        await row.Find("button.title").ClickAsync(new MouseEventArgs());
        row.SetParametersAndRender(p => p.Add(r => r.IsOpen, true));

        Assert.Equal(1, pressed);
        Assert.Equal(("open", false, "true"), (row.Find("li").GetAttribute("data-unfolds"), row.Find(".under > .fold").HasAttribute("inert"), row.Find("button.title").GetAttribute("aria-expanded")));
        Assert.Equal("What it gets", row.Find(".under > .fold > div").TextContent);
        await row.InvokeAsync(async () => await row.Instance.FocusAsync());
        JSInterop.VerifyFocusAsyncInvoke();
    }

    [Theory]
    [InlineData(Tone.Good, "ok", "Good")]
    [InlineData(Tone.Danger, "danger", "Not good")]
    [InlineData(Tone.Caution, "warn", "Look at this")]
    [InlineData(Tone.Info, "info", null)]
    public void WithoutATagItsToneIsASignAtTheStartThatIsReadAloud(Tone tone, string color, string? says)
    {
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "It can’t post in #scores").Add(r => r.Tone, tone));
        var sign = row.Find(".lead > svg.mark");

        Assert.Equal(color, row.Find("li").GetAttribute("data-tone"));
        Assert.Equal((says, says == null ? null : "img", says == null ? "true" : null), (sign.GetAttribute("aria-label"), sign.GetAttribute("role"), sign.GetAttribute("aria-hidden")));
    }

    [Fact]
    public void WithATagTheToneIsTheTagsAndNoSignStandsBeforeIt()
    {
        var row = RenderComponent<ListRow>(p => p.Add(r => r.Title, "HOLDTIGHT").Add(r => r.TagWords, "Banned").Add(r => r.Tone, Tone.Danger));

        Assert.Equal(("Banned", "danger"), (row.Find(".end > .piu-tag").TextContent, row.Find(".piu-tag").GetAttribute("data-tone")));
        Assert.Empty(row.FindAll(".lead"));
        Assert.Null(row.Find("li").GetAttribute("data-tone"));
    }

    [Fact]
    public void ATagThatLeadsIsToldFromAPictureThatDoes()
    {
        RenderFragment tag = builder =>
        {
            builder.OpenComponent<Tag>(0);
            builder.AddComponentParameter(1, nameof(Tag.Words), "Title");
            builder.CloseComponent();
        };

        Assert.Equal("tag", RenderComponent<ListRow>(p => p.Add(r => r.Title, "[GIMMICK] LV.7").Add(r => r.Lead, tag)).Find("li").GetAttribute("data-lead"));
        Assert.Equal("", RenderComponent<ListRow>(p => p.Add(r => r.Title, "Altale").Add(r => r.Lead, "<i>S21</i>")).Find("li").GetAttribute("data-lead"));
    }

    [Fact]
    public void ALineUnderTheNameCanBeMoreThanWords()
    {
        Assert.Equal("3 h ago", RenderComponent<ListRow>(p => p.Add(r => r.Title, "18 charts").AddChildContent("<time>3 h ago</time>")).Find(".words > .note > time").TextContent);
    }

    [Fact]
    public void OneThatDoesNotCountIsGreyAndOneThatIsComingIsOnlyShapes()
    {
        var coming = RenderComponent<ListRow>(p => p.Add(r => r.Title, "Friday bracket").Add(r => r.Load, Load.First)).Find("li");

        Assert.NotNull(RenderComponent<ListRow>(p => p.Add(r => r.Title, "Friday bracket").Add(r => r.Off, true)).Find("li").GetAttribute("data-off"));
        Assert.Equal(("true", ""), (coming.GetAttribute("aria-hidden"), coming.TextContent.Trim()));
        Assert.Equal(3, coming.QuerySelectorAll(".piu-skel").Length);
    }
}
