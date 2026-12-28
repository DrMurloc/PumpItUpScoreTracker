using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMapListTests : CommunityMapTestBase
{
    private static string[] Rows(IRenderedFragment page) => page.FindAll(".cm-row .cm-name").Select(name => name.TextContent).ToArray();

    private static string[] Offered(IRenderedFragment page) => page.FindAll(".cm-onmap button").Select(place => place.TextContent).ToArray();

    private static Task FindAsync(IRenderedFragment page, string words) => page.Find(".cm-tools input[type=search]").ChangeAsync(new() { Value = words });

    private static Task OrderAsync(IRenderedFragment page, string words) =>
        page.Find("[data-cm-order] select").ChangeAsync(new() { Value = page.FindAll("[data-cm-order] option").Single(option => option.TextContent.Trim() == words).GetAttribute("value") });

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task ItHasTheCommunitiesPlayersMadeAndSortsThemEveryWay()
    {
        Add("World", 400, Of(played: 9));
        Add("Peru", 300, Of(played: 8));
        Add("Beta", 10, Of(played: 5, titles: 1, pumbility: 900, passes: 2, folders: 1), last: Now.AddMinutes(-20));
        Add("alpha", 40, Of(played: 2, titles: 7, pumbility: 90, passes: 1, folders: 3, levels: 2), last: Now.AddMinutes(-10));
        Add("Gamma", 20, last: Now.AddDays(-30));
        Add("Delta", 30);
        Add("Epsilon", 5, Of(played: 1, passes: 80, levels: 9), last: Now.AddDays(-2));
        var page = Open();

        Assert.Equal(["alpha", "Beta", "Epsilon", "Gamma", "Delta"], Rows(page));
        foreach (var (order, first) in new[]
                 {
                     ("Most members", "alpha,Delta,Gamma,Beta,Epsilon"), ("A to Z", "alpha,Beta,Delta,Epsilon,Gamma"), ("Most players", "Beta,alpha,Epsilon,Gamma,Delta"), ("Most titles", "alpha,Beta,Epsilon,Gamma,Delta"),
                     ("Most PUMBILITY gained", "Beta,alpha,Epsilon,Gamma,Delta"), ("Most new passes", "Epsilon,Beta,alpha,Gamma,Delta"), ("Most folders cleared", "alpha,Beta,Epsilon,Gamma,Delta"), ("Most levels reached", "Epsilon,alpha,Beta,Gamma,Delta")
                 })
        {
            await OrderAsync(page, order);
            Assert.Equal(first, string.Join(",", Rows(page)));
        }
    }

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task ARowSaysWhatItGainedAndWhatTheReaderIsThere()
    {
        SignIn();
        Add("World", 400);
        Add("Example Crew", 1088, Of(played: 1, titles: 1, pumbility: 7.49, passes: 1234), CommunityPrivacyType.Private, CommunityRole.Admin, yours: new BoardPlaceRecord(5, 64), last: Now.AddHours(-3));
        var page = Open();
        await OrderAsync(page, "Most titles");

        var row = page.Find(".cm-row");

        Assert.Equal("1,088 members", row.QuerySelector(".meta")!.TextContent);
        Assert.Equal(["+1 title", "+7.4 PUMBILITY", "Communities: +1,234 passes"], row.QuerySelectorAll(".cm-own > span").Select(gain => gain.TextContent));
        Assert.Equal("+1 title", row.QuerySelector("[data-cm-on]")!.TextContent);
        Assert.Equal(["Private", "Communities: Admin", "Communities: You’re #5"], row.QuerySelectorAll(".piu-tag").Select(tag => tag.TextContent.Trim()));
        Assert.Equal(["1", "Communities: played (one)", "Communities: 3h ago"], row.QuerySelectorAll(".lit > *").Select(part => part.TextContent));
        Assert.Equal("/Community/Leaderboard?CommunityName=Example+Crew", row.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task ASearchFindsACommunityAndOffersAPlaceOnTheMap()
    {
        Add("World", 400);
        Add(Places.UnitedStates, 9);
        Add("Oregon", 4);
        Add("Nepal", 4);
        Add("Asia", 4);
        Add("Bío-Bío Pump");
        Add("Oregon Trail");
        var page = Open();

        await FindAsync(page, " oregon");
        Assert.Equal(["OROregon"], Offered(page));
        Assert.Equal("Oregon", page.Find(".cm-onmap button").GetAttribute("data-cm-visit"));
        Assert.Equal(["Oregon Trail"], Rows(page));

        await FindAsync(page, "bio");
        Assert.Equal(["Bío-Bío Pump"], Rows(page));

        await FindAsync(page, "a");
        Assert.Empty(Offered(page));

        await FindAsync(page, "Nowhere <b>");
        Assert.Equal("No community is called “Nowhere <b>”.", page.Find(".cm-none").TextContent);
        Assert.Empty(page.FindAll(".cm-none b"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task TheFirstTenStandThereAndAButtonShowsTheRest()
    {
        Add("World", 400);
        for (var i = 0; i < 12; i++) Add($"Crew {i:00}", last: Now.AddMinutes(-i));
        var page = Open();
        Assert.Equal(10, Rows(page).Length);

        var more = page.Find(".cm-more button");
        Assert.Equal("Communities: Show all 12", more.TextContent);
        await more.ClickAsync(new MouseEventArgs());

        Assert.Equal(12, Rows(page).Length);
        Assert.Empty(page.FindAll(".cm-more"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task OnlyAPublicOneTheReaderIsNotInCanBeJoinedFromIt()
    {
        SignIn();
        Add("World", 400);
        Add("Open", last: Now);
        Add("By invite", privacy: CommunityPrivacyType.PublicWithCode);
        Add("Mine", role: CommunityRole.Member);
        var page = Open();

        var join = Assert.Single(page.FindAll(".cm-row .piu-btn"));
        Assert.Equal("Join Open", join.GetAttribute("aria-label"));
        await join.ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(It.Is<JoinCommunityCommand>(command => command.CommunityName == "Open"), It.IsAny<CancellationToken>()), Times.Once);
    }
}
