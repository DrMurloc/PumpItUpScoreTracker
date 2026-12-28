using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapPeopleTests : RecapTestBase
{
    private static readonly Guid Crew = Guid.NewGuid();
    private static readonly RecapPerson Eight = new(Guid.NewGuid(), "PLAYEREIGHT", null) { Country = "Chile" };

    private static readonly RecapSummary Yours = new(false)
    {
        Type = PlayerType2026.Hipster, Year = KindOfYear2026.TheMarathon, Badges = [Badge2026.PumpMashter, Badge2026.LeftItOnRead],
        Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 987_789) }
    };

    private static readonly RecapSummary Theirs = new(false)
    {
        Type = PlayerType2026.Hipster, Year = KindOfYear2026.TheRebuild, Badges = [Badge2026.PumpMashter, Badge2026.FeetFirst],
        Achievements = new Dictionary<Achievement2026, Achieved>
        {
            [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 912_219), [Achievement2026.AnyDayNow] = new(LogIn.Id, 14, null, 996_020),
            [Achievement2026.DinnerForEight] = new(null, null, null, null)
        }
    };

    private static readonly RecapShared Shared = new(1_146)
    {
        PlayersOnPhoenix2 = 718, PlayersOnRise = 28,
        BadgeHolders = new Dictionary<Badge2026, int> { [Badge2026.PumpMashter] = 49, [Badge2026.FeetFirst] = 7 },
        AchievementHolders = new Dictionary<Achievement2026, int>
            { [Achievement2026.TacoCat] = 152, [Achievement2026.AnyDayNow] = 61, [Achievement2026.DinnerForEight] = 368 }
    };

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawWith(RecapSummary theirs, RecapSummary? yours = null)
    {
        return Draw(Seen(SeenBy(DeckOf() with { Communities = [new CommunitySlide(Crew, [new Somebody(Eight.Id, theirs.Type)], 2)] }, true, Eight) with
        {
            Shared = Shared, Communities = new Dictionary<Guid, string> { [Crew] = "Example Crew" },
            Summaries = new Dictionary<Guid, RecapSummary> { [PlayerOne] = yours ?? Yours, [Eight.Id] = theirs }
        }, LogIn));
    }

    private static IElement PageOf(IRenderedComponent<Web.Components.Recaps.Year2026.Deck> deck)
    {
        return OpenedAsTheScriptDoes(deck, $"sh-who-{Eight.Id}");
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void SomebodysPageSaysWhoTheyAreAndWhatYouHaveInCommon()
    {
        var page = PageOf(DrawWith(Theirs));

        Assert.Equal("PLAYEREIGHT", Words(page.QuerySelector("h2")!));
        Assert.Equal(new[] { "Example Crew", "Chile" }, page.QuerySelectorAll(".from > *").Select(Words));
        Assert.Equal(new[] { "Hipster", "The Rebuild" }, page.QuerySelectorAll(".is > .thing > b").Select(Words));
        Assert.Equal("Hipster", Words(page.QuerySelector(".is .too > b")!));
        Assert.EndsWith("You too.", Words(page.QuerySelector(".is .too")!));
        Assert.Equal(new[] { "Pump Mashter 49 of 718 players", "Taco Cat Log In S20 152 of 718 players" }, page.QuerySelectorAll(".first li").Select(Words));
        Assert.Equal("What PLAYEREIGHT has been up to", Words(page.QuerySelectorAll("h3")[1]));
        Assert.Equal(new[] { "Any Day Now Log In S20 61 of 718 players", "Feet First 7 of 28 players", "Dinner for Eight 368 of 718 players" },
            page.QuerySelectorAll("section:not(.first) li").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void WhatIsAboutOneThingSaysWhichAndTheRestIsOnlyNamed()
    {
        var page = PageOf(DrawWith(new RecapSummary(false)
        {
            Badges = [Badge2026.TheNationalAnthem, Badge2026.FanClubPresident, Badge2026.OneFolderAtATime, Badge2026.FeetFirst],
            Achievements = new Dictionary<Achievement2026, Achieved>
            {
                [Achievement2026.TheWholeSongAndDance] = new(LogIn.Id, 12, null, null), [Achievement2026.TheLastStand] = new(LogIn.Id, 3, null, null),
                [Achievement2026.HandHolders] = new(LogIn.Id, null, null, null),
                [Achievement2026.SpecialSnowflake] = new(null, 1, 718, null), [Achievement2026.NewShoes] = new(null, 11, null, null)
            },
            WhatNumbersDontTell =
            [
                new BadgeProof.TheNationalAnthem(LogIn.Id, 9, 21), new BadgeProof.FanClubPresident("Doin", 4.2),
                new BadgeProof.OneFolderAtATime(ChartType.Single, 17, 34, 58), new AchievementProof.SpecialSnowflake("[DRILL] EXPERT", .001)
            ]
        }, new RecapSummary(false)));

        Assert.Equal(new[]
        {
            "The National Anthem Log In 0 of 718 players", "Fan Club President Doin 0 of 718 players", "One Folder at a Time S17 0 of 718 players",
            "The Whole Song and Dance Log In 0 of 718 players", "The Last Stand Log In S20 0 of 718 players", "Hand Holders Log In S20 0 of 718 players",
            "Special Snowflake [DRILL] EXPERT 0 of 718 players", "New Shoes? 0 of 718 players", "Feet First 7 of 28 players"
        }, page.QuerySelectorAll("section li").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void AnAchievementWhoseChartIsGoneIsOnlyNamed()
    {
        var page = PageOf(DrawWith(new RecapSummary(false)
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
            {
                [Achievement2026.TacoCat] = new(Guid.NewGuid(), null, null, 912_219), [Achievement2026.TheWholeSongAndDance] = new(Guid.NewGuid(), 12, null, null)
            }
        }, new RecapSummary(false)));

        Assert.Equal(new[] { "The Whole Song and Dance 0 of 718 players", "Taco Cat 152 of 718 players" }, page.QuerySelectorAll("section li").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void ABadgeCalledLikeATypeIsNotTakenForTheType()
    {
        var deck = DrawWith(Theirs with { Type = PlayerType2026.PumpMashter }, Yours with { Type = PlayerType2026.PumpMashter });
        var page = PageOf(deck);

        Assert.StartsWith("Pump Mashter", Words(page.QuerySelector(".is .too")!));
        Assert.EndsWith("You too.", Words(page.QuerySelector(".is .too")!));
        Assert.Contains("Pump Mashter 49 of 718 players", page.QuerySelectorAll(".first li").Select(Words));
        Assert.All(deck.FindAll("template[data-part]").GroupBy(part => part.GetAttribute("data-part")), part => Assert.Single(part));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void ItAsksAboutOneChartAndWhatHappenedOnIt()
    {
        var page = PageOf(DrawWith(Theirs));

        Assert.Equal("Log In S20?", Words(page.QuerySelector(".ask .song")!));
        Assert.Equal("14 plays, best 996,020.", Words(page.QuerySelector(".ask p")!));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void AStoryWhoseChartIsGoneIsLeftOutForTheNextOne()
    {
        var page = PageOf(DrawWith(Theirs with
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
                { [Achievement2026.AnyDayNow] = new(Guid.NewGuid(), 14, null, 996_020), [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 912_219) }
        }));

        Assert.Equal("912,219, the same backward.", Words(page.QuerySelector(".ask p")!));
        Assert.Null(PageOf(DrawWith(new RecapSummary(false))).QuerySelector(".ask"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void WhatTheyHaveAloneIsTheRarestTenAndACountOfTheRest()
    {
        var page = PageOf(DrawWith(new RecapSummary(false) { Badges = Enum.GetValues<Badge2026>()[..14] }, new RecapSummary(false)));

        Assert.Equal(10, page.QuerySelectorAll("section li").Length);
        Assert.Equal("and 4 more", Words(page.QuerySelector(".rest")!));
        Assert.Empty(page.QuerySelectorAll(".is > *"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void ABadgeThatNamesItsHolderNamesThemAndNotThePlayer()
    {
        var page = PageOf(DrawWith(new RecapSummary(false) { Badges = [Badge2026.AWildNameAppeared] }));

        Assert.Equal("A Wild PLAYEREIGHT Appeared", Words(page.QuerySelector("section li b")!));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    public void WhereverSomebodyIsNamedTheirPageIsADoorAway()
    {
        var deck = Draw(Seen(DeckOf() with
        {
            Year = AYear(new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>()), 103, PlayerTwo.Id),
            Type = AType(PlayerType2026.Hipster, null, .95, PlayerTwo.Id)
        }, true, PlayerTwo));

        var door = $"button[data-sheet=sh-who-{PlayerTwo.Id}]";
        Assert.Equal("PLAYERTWO", Words(Behind(deck, "sh-year").QuerySelector(door)!));
        Assert.Equal("PLAYERTWO", Words(Behind(deck, "sh-type").QuerySelector(door)!));
        Assert.Equal("PLAYERTWO", Words(Behind(deck, $"sh-who-{PlayerTwo.Id}").QuerySelector("h2")!));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-009")]
    [Trait("Verifies", "Y26-022")]
    public void ThePlayersOwnPageIsAllTheirsAndEverythingOnItIsADoorToItsPage()
    {
        var deck = DrawWith(Theirs, Yours with { Badges = Enum.GetValues<Badge2026>() });
        var page = OpenedAsTheScriptDoes(deck, $"sh-who-{PlayerOne}");

        Assert.Equal(("PLAYERONE", "All yours"), (Words(page.QuerySelector("h2")!), Words(Assert.Single(page.QuerySelectorAll("h3")))));
        Assert.Equal(44, page.QuerySelectorAll("section li").Length);
        Assert.Null(page.QuerySelector(".ask"));
        Assert.DoesNotContain("You too.", Words(page));
        Assert.All(page.QuerySelectorAll(".thing").Concat(PageOf(deck).QuerySelectorAll(".thing")),
            thing => Assert.NotNull(Behind(deck, thing.GetAttribute("data-sheet")!)));
    }

    [Theory]
    [InlineData(false, false, "Pick a flag, find your people.", "/Account")]
    [InlineData(false, true, "Pick a flag.", "/Account")]
    [InlineData(true, false, "Find your people.", "/Communities")]
    [Trait("Verifies", "Y26FLAG-006")]
    public void WhatIsMissingIsAskedForOnce(bool hasAFlag, bool hasACommunity, string title, string address)
    {
        var slide = Assert.Single(DrawMissing(hasAFlag, hasACommunity, true).FindAll(".s.invite"));

        Assert.Equal(title, Words(slide.QuerySelector("h2")!));
        Assert.Equal(address, slide.QuerySelector("a.press")!.GetAttribute("href"));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    [Trait("Verifies", "Y26FLAG-006")]
    public void NobodyElseIsAskedAndNothingThatIsThereIsAskedFor(bool hasAFlag, bool hasACommunity, bool isYours)
    {
        Assert.Empty(DrawMissing(hasAFlag, hasACommunity, isYours).FindAll(".s.invite"));
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawMissing(bool hasAFlag, bool hasACommunity, bool isYours)
    {
        return Draw(Seen(SeenBy(DeckOf() with
        {
            Year = AYear(new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>())),
            Flag = hasAFlag ? new FlagSlide("Chile", Array.Empty<Somebody>(), 0) : null,
            Communities = hasACommunity ? [new CommunitySlide(Crew, Hidden(1, null), 2)] : []
        }, isYours) with { Communities = new Dictionary<Guid, string> { [Crew] = "Example Crew" } }));
    }
}
