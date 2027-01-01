using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Pql;
using Xunit;

namespace ScoreTracker.Tests.Components.Pql;

public sealed class PqlFieldTests : PqlTestBase
{
    [Fact]
    [Trait("Verifies", "PQL-017")]
    public async Task WhatTheFieldAsksIsAskedOfTheMixAndTheReader()
    {
        var field = Field(mix: MixEnum.Rise, with: asks => asks.Add(f => f.CameByLink, true));

        await AskAsync(field, new FilterAskedEventArgs
        {
            Put = 1, Number = 1, Text = "level = S20 ", Caret = 12, Before = "level = S20", From = 6, To = 7,
            Wish = FilterWish.List, Finger = true
        });

        var asked = Asked[^1];
        Assert.Equal((MixEnum.Rise, (Guid?)PlayerOne, "level = S20 ", (int?)12),
            (asked.Mixes.Single(), asked.UserId, asked.Text, asked.Caret));
        Assert.Equal(("level = S20", new PqlHelpPlace(6, 7), PqlWish.List, true, true),
            (asked.Before!, asked.Pressed!, asked.Asked, asked.IsFinger, asked.CameByLink));
        Assert.Equal("Length", asked.Fields.Single(word => word.Field == "duration").Name);
        Assert.Equal((false, "Artist", "New in this mix"), (asked.OffersEveryMix, NameOf("artist"), NameOf("debut")));

        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        await AskAsync(Field(), new FilterAskedEventArgs { Put = 1, Number = 1, Text = "", Caret = 0 });

        Assert.Equal((true, "Song artist", "New on this mix"), (Asked[^1].OffersEveryMix, NameOf("artist"), NameOf("debut")));

        string NameOf(string field) => Asked[^1].Fields.Single(word => word.Field == field).Name;
    }

    [Fact]
    [Trait("Verifies", "PQL-016")]
    public async Task ThePageHearsEveryAnswerButNoneThatIsNoLongerWanted()
    {
        var heard = new List<string>();
        var slow = new TaskCompletionSource<PqlHelp>();
        var field = Field(with: asks => asks.Add(f => f.OnHelp, help => heard.Add(help.Text)));
        Mediator.Setup(m => m.Send(It.Is<GetPqlHelpQuery>(q => q.Text == "lev"), It.IsAny<CancellationToken>()))
            .Returns(slow.Task);

        var first = AskAsync(field, new FilterAskedEventArgs { Put = 1, Number = 1, Text = "lev", Caret = 3 });
        await AskAsync(field, new FilterAskedEventArgs { Put = 1, Number = 2, Text = "level", Caret = 5 });
        slow.SetResult(About("lev"));
        await first;

        Assert.Equal(["", "level"], heard);
    }

    [Fact]
    [Trait("Verifies", "PQL-024")]
    public async Task WhatTheAnswerWroteStandsInTheFieldAndOnThePage()
    {
        var texts = new List<string>();
        var field = Field(with: asks => asks.Add(f => f.ValueChanged, texts.Add));
        Answer = _ => About("level between S20-S22 ") with { WrittenCaret = 22 };

        await AskAsync(field, new FilterAskedEventArgs { Put = 1, Number = 1, Text = "s20-22 ", Caret = 7, Before = "s20-22" });

        Assert.Equal(["s20-22 ", "level between S20-S22 "], texts);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void AnotherMixIsAskedAnew()
    {
        var field = Field("level = S20");
        Asked.Clear();

        field.SetParametersAndRender(asks => asks.Add(f => f.Mixes, [MixEnum.Rise]));

        Assert.Contains(Asked, asked => asked.Mixes.Single() == MixEnum.Rise && asked.Text == "level = S20");
        Assert.DoesNotContain(Asked, asked => asked.Mixes.Single() != MixEnum.Rise);
    }

    private static async Task<IRenderedComponent<HowToFilter>> OpenTheGuideAsync(IRenderedComponent<PqlField> field)
    {
        var guide = field.FindComponent<HowToFilter>();
        await guide.Find("dialog").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = true });
        return guide;
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public async Task TheGuideShowsEachExampleWithItsNumber()
    {
        Answer = asked => About(asked.Text) with { Count = asked.Text.Length };
        var field = Field("level = S20");
        Assert.DoesNotContain(Asked, asked => asked.Text == "songType <> 'Remix'");

        var guide = await OpenTheGuideAsync(field);

        Assert.Equal(17, guide.FindAll(".pql-guide .pql-play ~ section .pql-try").Count);
        var tries = guide.FindAll(".pql-try").Select(one => (one.QuerySelector("code")!.TextContent,
            one.QuerySelector(".n")!.TextContent, one.QuerySelector(".says")!.TextContent)).ToArray();
        Assert.Equal(17, tries.Length);
        Assert.Contains(("songType <> 'Remix'", "19", "Everything but this."), tries);
        Assert.Contains(("songType in ('Remix', 'Full Song')", "34", "Any one of these. notin is none of them."), tries);
        Assert.Contains(tries, one => one.Item3 == "What … or … and … becomes");
        Assert.Equal(["and and or are read from left to right", "not goes on to the end", "<> keeps what nobody knows", "A chart has up to three skills", "“You” is whoever looks"],
            guide.FindAll(".pql-odd > b").Select(title => title.TextContent));
        Assert.Equal(["Keys", "With your thumb"], guide.FindAll("section > h3").Skip(2).Select(title => title.TextContent));
        Assert.Equal(["single"], guide.FindAll(".pql-try")[0].QuerySelectorAll("[data-side]")
            .Select(level => level.GetAttribute("data-side")));
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public async Task WithTheToggleTheGuideShowsWhatCanBeAskedAboutAChartsLife()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);

        var guide = await OpenTheGuideAsync(Field());

        Assert.Equal(26, guide.FindAll(".pql-try").Count);
        Assert.Contains("Passed: here, or anywhere?", guide.FindAll(".pql-odd > b").Select(title => title.TextContent));
        var signedOut = (await OpenTheGuideAsync(Field(isSignedIn: false))).FindAll(".pql-try")
            .Select(one => one.QuerySelector("code")!.TextContent).ToArray();
        Assert.Contains("onMix = 'XX' and onMix <> 'Phoenix 2'", signedOut);
        Assert.DoesNotContain(signedOut, filter => filter.Contains("passed", StringComparison.Ordinal));
        Assert.Contains(guide.FindAll(".pql-try"), one => one.QuerySelector("code")!.TextContent == "debutMix = 'NX2'" &&
                                                          one.QuerySelector(".says")!.TextContent == "Where a chart first came out.");
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public async Task AnExampleIsTriedInAFieldOfItsOwnAndJoinsTheFilterOnceItIsAdded()
    {
        var texts = new List<string>();
        var runs = new List<FilterRun>();
        Answer = asked => asked.Add == null ? About(asked.Text) : About($"{asked.Text} and {asked.Add}") with { Count = 135 };
        var field = Field("level = S20", with: asks => asks.Add(f => f.ValueChanged, texts.Add).Add(f => f.OnRun, runs.Add));
        var guide = await OpenTheGuideAsync(field);

        await guide.FindAll(".pql-try").Single(one => one.TextContent.Contains("songType <> 'Remix'"))
            .ClickAsync(new MouseEventArgs());

        Assert.Equal("songType <> 'Remix'", guide.Find(".piu-filterfield").GetAttribute("data-stands"));
        Assert.Empty(texts);

        await guide.FindAll("button").Single(button => button.TextContent == "Add to mine").ClickAsync(new MouseEventArgs());

        Assert.Equal(["level = S20 and songType <> 'Remix'"], texts);
        Assert.Equal([new FilterRun("level = S20 and songType <> 'Remix'", 135, RunBy.Enter)], runs);
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public async Task WhoIsNotSignedInSeesNothingAboutThemInTheGuide()
    {
        var field = Field(isSignedIn: false);

        var guide = await OpenTheGuideAsync(field);

        Assert.Equal("level between 15-17 and songType = 'Arcade'",
            guide.Find(".piu-filterfield").GetAttribute("data-stands"));
        Assert.DoesNotContain(guide.FindAll(".pql-try"), one => one.TextContent.Contains("passed"));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public async Task HowToFilterOpensTheGuideBesideTheField()
    {
        Answer = asked => About(asked.Text) with
        {
            List = new PqlHelpOffers(PqlShape.Fields,
                [new PqlHelpGroup(null, [new PqlHelpOffer("guide", PqlOfferKind.Guide, "")])])
        };
        var field = Field();

        await AskAsync(field, new FilterAskedEventArgs { Put = 1, Number = 1, Text = "", Caret = 0 });

        Assert.Equal($"#{field.Find("dialog").Id}", field.Find("[data-id=guide]").GetAttribute("data-opens"));
    }

    [Fact]
    [Trait("Verifies", "PQL-024")]
    public async Task ThePagesOwnButtonRunsWhatStandsThere()
    {
        Answer = asked => About(asked.Text) with { IsWhole = asked.Text == "level = S20", WrittenCaret = 0 };
        var field = Field("level = S20");

        Assert.True(await field.InvokeAsync(() => field.Instance.RunAsync()));
        Assert.Equal(PqlWish.Charts, Asked[^1].Asked);
        Assert.False(await field.InvokeAsync(() => Field("level =").Instance.RunAsync()));
    }
}
