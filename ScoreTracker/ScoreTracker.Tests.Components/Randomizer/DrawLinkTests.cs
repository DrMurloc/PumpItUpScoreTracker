using Bunit;
using Microsoft.AspNetCore.WebUtilities;
using ScoreTracker.Components;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class DrawLinkTests : RandomizerTestBase
{
    [Fact]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorIsLedToTheSignInAndBackToTheirDraw()
    {
        var page = await PageOfAsync("2 level = S20", "1 level = D21");
        var cards = CardsOn(page);

        var save = page.Find(".rz-head .piu-menu a");
        Assert.Equal(["Save as preset", "Needs an account"], [save.QuerySelector("span")!.ChildNodes[0].TextContent.Trim(), save.QuerySelector("small")!.TextContent]);
        Assert.DoesNotContain(page.FindAll(".rz-head .piu-menu > *"), row => row.TextContent.Trim() == "Presets");
        Assert.Empty(page.FindAll($"#rz-presets, #{SaveAsPreset.Name}"));
        var back = QueryHelpers.ParseQuery(new Uri(new Uri("http://localhost"), save.GetAttribute("href")!).Query)[SignInReturnUrl.QueryKey].ToString();
        Assert.StartsWith("/Mix/Set?mix=Phoenix2&redirectUrl=%2fChartRandomizer#", back);
        Assert.Equal(back, SignInReturnUrl.Sanitize(back));

        DisposeComponents();
        SignIn();
        Address($"/ChartRandomizer{back[back.IndexOf('#')..]}");
        Assert.Equal(cards, CardsOn(Page()));
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(60, false)]
    [Trait("Verifies", "SIGNIN-008")]
    public void ALinkThatWouldBeTooLongForASignInGoesWithoutItsCards(int cards, bool hasCards)
    {
        var plan = DrawPlan.From([DrawBucket.From(1, 20, "level between S20-S22"), DrawBucket.From(2, 20, "level = S23"), DrawBucket.From(3, 20, "level = S24")]);
        var draw = new OpenDraw(MixEnum.Rise, plan, Enumerable.Range(0, cards).Select(i => new OpenCard(Guid.NewGuid(), Guid.NewGuid(), plan.Buckets[i % 3])).ToArray());

        var link = DrawLink.ForASignIn(draw);

        Assert.True(link.Length <= 1000);
        var read = DrawLink.Read($"http://localhost{link}", MixEnum.Rise)!;
        Assert.Equal((plan, hasCards, hasCards ? cards : 0), (read.Draw.Plan, read.HasItsCards, read.Draw.Cards.Count));
        Assert.True(SignInReturnUrl.Append("/Login", link).Length < 2048);
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    public void APlanThatIsTooLongByItselfLeadsBackToThePageOnItsMix()
    {
        var plan = DrawPlan.From(Enumerable.Range(1, 30).Select(i => DrawBucket.From(i, 3, "level between S20-S22 and songType = 'Arcade' and passed = false")));

        Assert.Equal("/Mix/Set?mix=Rise&redirectUrl=%2fChartRandomizer", DrawLink.ForASignIn(new OpenDraw(MixEnum.Rise, plan, [])));
    }

    [Fact]
    [Trait("Verifies", "RAND-028")]
    [Trait("Verifies", "RAND-019")]
    public void AnAddressWithAPlanAloneDealsItsCards()
    {
        var plan = DrawPlan.From([DrawBucket.From(1, 4, "level between S20-S22")]);
        Address($"/ChartRandomizer#{DrawLink.Write(new OpenDraw(MixEnum.Phoenix2, plan, []), withCards: false)}");

        var page = Page();

        Assert.Equal((4, "level between S20-S22"), (CardsOn(page).Length, FilterOn(page)));
        Assert.Empty(page.FindAll("[data-down]"));
    }
}
