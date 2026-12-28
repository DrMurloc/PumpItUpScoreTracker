using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapYearTests : RecapTestBase
{
    private static readonly Chart IoliteSky = ChartOf("Iolite Sky", ChartType.Single, 23);
    private static readonly Chart GoodNight = ChartOf("Good Night", ChartType.Single, 23);
    private static readonly Chart Napalm = ChartOn(MixEnum.Phoenix, "Napalm", ChartType.Double, 23);
    private static readonly IReadOnlyList<SoFar> NoDays = Array.Empty<SoFar>();
    private static readonly WhatHappened Rebuild = new WhatHappened.TheRebuild(199, 66, NoDays);

    public static TheoryData<WhatHappened, string[]> WhatEachKindSays => new()
    {
        { Rebuild, ["You’ve won back 199 old passes, and 66 came out better than before."] },
        { new WhatHappened.TheRebuild(61, 0, NoDays), ["You’ve won back 61 old passes."] },
        { new WhatHappened.NewGround(149, 232), ["You left the old charts behind.", "149 of the 232 charts you passed on Phoenix 2 were ones you’d never passed before."] },
        { new WhatHappened.NewGroundOnPhoenix(40, 66), ["You passed 40 charts for the first time.", "You scored 66 charts this year."] },
        { new WhatHappened.TheUpgrade(388, 302, Array.Empty<int>()), ["You replayed 388 old charts and beat your old score on 302 of them."] },
        { new WhatHappened.TheUpgradeOnPhoenix(31, null), ["You beat 31 of your own old scores."] },
        { new WhatHappened.TheBreakthrough(ChartType.Single, 22, 23, IoliteSky.Id, null, null, null), ["Your hardest singles pass on Phoenix was S22. Now it’s S23: Iolite Sky."] },
        { new WhatHappened.TheBreakthrough(ChartType.Double, 21, 23, IoliteSky.Id, null, null, null), ["Your hardest doubles pass on Phoenix was D21. Now it’s D23: Iolite Sky."] },
        { new WhatHappened.TheBreakthrough(ChartType.Single, 22, 23, Guid.NewGuid(), null, null, null), ["Your hardest pass was S22. Now it’s S23."] },
        { new WhatHappened.TheBreakthroughOnPhoenix(ChartType.Single, 18, 19, 7), ["Your hardest pass was S18. Now it’s S19.", "You scored seven charts this year."] },
        { new WhatHappened.TheBreakthroughOnPhoenix(ChartType.Double, 22, 23, null) { FirstChartWhenNotTheirHardestOfAll = Napalm.Id }, ["Your hardest doubles pass on Phoenix was D22. Now it’s D23: Napalm."] },
        { new WhatHappened.TheGrudgeMatch(GoodNight.Id, [false, true, false, true]), ["One chart took over.", "Good Night S23: two fails, two passes."] },
        { new WhatHappened.TheGrudgeMatch(GoodNight.Id, [false, false, true]), ["One chart took over.", "Good Night S23: two fails, one pass."] },
        { new WhatHappened.TheGrudgeMatch(Guid.NewGuid(), [false]), ["One chart took over."] },
        { new WhatHappened.TheComeback(55, new DateOnly(2026, 10, 2), 391, new DateOnly(2026, 7, 9), new DateOnly(2026, 11, 28)), ["55 days without a step, on either game. Then, on October 2, you were back.", "391 plays since."] },
        { new WhatHappened.TheClimb(ChartType.Single, 23, 26, Array.Empty<HardestOfADay>()), ["You started at S23 and finished at S26."] },
        { new WhatHappened.TheClimbOnPhoenix(17.26, 19, 12), ["Your competitive level went from 17.3 to 19.0.", "You scored 12 charts this year."] },
        { new WhatHappened.TheMarathon([new DateOnly(2026, 7, 9), new DateOnly(2026, 7, 11)]), ["You were on a pad 2 days."] },
        { new WhatHappened.TheDebut(NoDays), ["Your story here starts this year."] },
        { new WhatHappened.TheDebut(NoDays) { WasHereBefore = true, FirstPlay = new FirstPlay(IoliteSky.Id, new DateOnly(2026, 8, 6)) }, ["This is the year you really got going.", "First song on record: Iolite Sky S23, August 6."] },
        { new WhatHappened.TheDebut(NoDays) { PlaceAmongRisePlayers = 26 }, ["Your story here starts this year.", "You’re the 26th player to bring Rise scores."] },
        { new WhatHappened.TheCameo(21, 2, 920, true), ["You stopped by Phoenix 2 for 21 songs, in two sessions.", "920 Phoenix passes say you know your way around."] },
        { new WhatHappened.TheCameo(4, 1, null, false), ["You stopped by Phoenix 2 for four songs, in one session."] },
        { new WhatHappened.TheCameo(1, null, null, false), ["You stopped by Phoenix 2 for one song."] },
        { new WhatHappened.TheHoldout([new DateOnly(2026, 7, 9)], new PlaysSince(176, 7), 204), ["Phoenix 2 came out. You stayed.", "176 plays on Phoenix since, over seven days.", "You scored 204 charts this year."] },
        { new WhatHappened.TheHoldout([new DateOnly(2026, 3, 1), new DateOnly(2026, 7, 30)], null, null), ["Phoenix 2 came out. You stayed.", "Last seen on Phoenix on July 30."] },
        { new WhatHappened.TheLastDance(new DateOnly(2026, 6, 24), 534, null, 2), ["Last seen on Phoenix in June, before Phoenix 2 came out.", "534 passed charts, right where you left them."] },
        { new WhatHappened.TheLastDance(new DateOnly(2026, 6, 25), null, null, 0), ["Last seen on Phoenix in June, just as Phoenix 2 came out."] },
        { new WhatHappened.TheCrossover(1_631, true), ["You moved from the pad to the keyboard.", "1,631 charts on Rise, more than on Phoenix and Phoenix 2 together."] },
        { new WhatHappened.TheCrossover(829, false), ["You moved from the pad to the keyboard.", "829 charts on Rise, and none on a pad this year."] }
    };

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawYear(YearSlide year, bool isYours = true,
        params RecapPerson[] others)
    {
        return Draw(Seen(DeckOf() with { Year = year }, isYours, others));
    }

    [Theory]
    [MemberData(nameof(WhatEachKindSays))]
    [Trait("Verifies", "Y26-004")]
    public void EachKindOfYearSaysWhatHappenedInThePlayersOwnNumbers(WhatHappened what, string[] lines)
    {
        var year = Draw(Opened(DeckOf() with { Year = AYear(what) }, charts: [IoliteSky, GoodNight, Napalm])).Find(".year");

        Assert.Equal(lines, year.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal(3, year.QuerySelectorAll(".st").Length);
        Assert.All(year.QuerySelectorAll(".st"), board => Assert.NotEmpty(board.QuerySelectorAll(".tb")));
        Assert.Equal(what is WhatHappened.TheBreakthroughOnPhoenix { FirstChartWhenNotTheirHardestOfAll: not null },
            (DeckOf() with { Year = AYear(what) }).MixesOfItsCharts().Contains(MixEnum.Phoenix));
    }

    [Theory]
    [InlineData(103, "One in seven players had this kind of year.")]
    [InlineData(20, "One in 31 players had this kind of year.")]
    [InlineData(19, "Only 19 players had this kind of year.")]
    [InlineData(2, "Only two players had this kind of year.")]
    [InlineData(1, "Nobody else had this kind of year.")]
    [Trait("Verifies", "Y26-004")]
    public void ItSaysHowRareTheirKindOfYearWas(int players, string says)
    {
        Assert.Equal(says, Words(DrawYear(AYear(Rebuild, players)).Find(".year .crowd p")));
    }

    [Theory]
    [InlineData("en-US", "The Rebuild", "TheRebuild")]
    [InlineData("fr-FR", "La rénovation", "Larénovation")]
    [InlineData("ko-KR", "재건축", "재건축")]
    [Trait("Verifies", "Y26-004")]
    public void ItsNameStandsInMetalOnEachOfTheThreeBoards(string language, string name, string letters)
    {
        In(language);
        var title = DrawYear(AYear(Rebuild)).Find(".year h2");

        Assert.Equal(name, title.GetAttribute("aria-label"));
        Assert.All(title.QuerySelectorAll(".st"), board => Assert.Equal(letters,
            string.Concat(board.QuerySelectorAll("clipPath").Select(letter => letter.TextContent.Trim()))));
    }

    [Fact]
    [Trait("Verifies", "Y26-004")]
    public void TheNameIsWrittenBehindTheSlideAsOnIt()
    {
        In("it-IT");

        var deck = DrawYear(AYear(new WhatHappened.TheLastDance(new DateOnly(2026, 6, 24), 534, null, 2)));

        Assert.Equal("L’ultimo ballo", Behind(deck, "sh-year").QuerySelector("#t-sh-year .label")!.GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "Y26-004")]
    public void ThePageBehindItSaysWhatTheKindMeansAndHowManyHadEachOfTheThirteen()
    {
        var page = Behind(DrawYear(AYear(Rebuild)), "sh-year");

        Assert.Equal("Went back for the old charts.", Words(page.QuerySelector(".means")!));
        Assert.Equal("103 of 703 players had this kind of year.", Words(page.QuerySelector(".how")!));
        Assert.Equal(13, page.QuerySelectorAll("li").Length);
        Assert.Equal("The Rebuild 103 Went back for the old charts.", string.Join(' ',
            page.QuerySelector("li[aria-current=true]")!.Children.Skip(1).Select(Words)));
        Assert.Equal("The Rebuild", page.QuerySelector("#t-sh-year .label")!.GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(true, "You know three of them")]
    [InlineData(false, null)]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-015")]
    public void WhoTheyKnowIsNamedToThoseWhoMaySeeThemAndCountedOtherwise(bool isYours, string? heading)
    {
        var (one, two, hidden) = (new RecapPerson(Guid.NewGuid(), "SOCKS", null), new RecapPerson(Guid.NewGuid(), "SHOES", null), Guid.NewGuid());
        var deck = DrawYear(AYear(Rebuild, 103, one.Id, hidden, two.Id), isYours, one, two);
        var page = Behind(deck, "sh-year");

        Assert.Equal(heading, page.QuerySelector("h3") is { } h3 ? Words(h3) : null);
        Assert.Equal(new[] { "SOCKS", "SHOES" }, NamesIn(page));
        Assert.Equal(("and 100 more", "sh-year"), (Words(page.QuerySelector("button.and")!), page.QuerySelector("button.and")!.GetAttribute("data-whole")));
        Assert.DoesNotContain(hidden.ToString(), deck.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "DECK-030")]
    public void EverybodyElseWhoHadThatYearComesBehindTheOnesTheyKnow()
    {
        var people = PeopleNamed([.. Enumerable.Range(0, 14).Select(i => $"MATE{i}"), "ZED", "ada"]);
        var seen = SeenBy(DeckOf() with { Year = AYear(Rebuild, 103, [.. people[..14].Select(person => person.Id)]) }, true, people) with
        {
            Summaries = people.Append(new RecapPerson(PlayerOne, "PLAYERONE", null)).ToDictionary(person => person.Id, _ => new RecapSummary(false) { Year = KindOfYear2026.TheRebuild })
        };

        var whole = Behind(AskFor("sh-year", seen, LogIn), "sh-year").QuerySelector("[data-list]")!;

        Assert.Equal(people[..14].Select(person => person.Name).Append("ada").Append("ZED"), NamesIn(whole));
        Assert.Equal(["and 88 more", "86 private"], whole.QuerySelectorAll("p.and").Select(Words));
        Assert.Equal(14, NamesIn(Behind(Draw(Seen(seen, LogIn)), "sh-year")).Count());
    }

    [Fact]
    [Trait("Verifies", "DECK-018")]
    public void TheSlideOpensThatPageThroughItsNameTheCrowdAndItsDoor()
    {
        var year = DrawYear(AYear(Rebuild)).Find(".year");

        Assert.Equal(new[] { "H2", "DIV", "BUTTON" },
            year.QuerySelectorAll("[data-sheet=sh-year]").Select(way => way.TagName));
        Assert.Equal("The Rebuild", year.QuerySelector("button.door")!.GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "DECK-018")]
    public void APageBehindASlideWaitsInATemplateSoNothingOfItIsLoaded()
    {
        var deck = DrawYear(AYear(Rebuild, 103, PlayerTwo.Id), true, PlayerTwo);

        Assert.Empty(deck.FindAll("dialog, dialog img"));
        Assert.Contains("https://piuimages.arroweclip.se/small/avatars/two.webp",
            Behind(deck, "sh-year").QuerySelector(".mate img")!.GetAttribute("src"));
    }

    [Theory]
    [InlineData(false, "en-US", "Updated January 14")]
    [InlineData(true, "en-US", "Final. Worked out January 14.")]
    [InlineData(false, "fr-FR", "Mis à jour le 14 janvier")]
    [Trait("Verifies", "DECK-020")]
    public void UnderTheLastSlideStandsHowFreshTheNumbersAre(bool isFinal, string language, string says)
    {
        In(language);
        var recap = Seen(SeenBy(DeckOf() with { Year = AYear(Rebuild) }, true) with { WorkedOutOn = new DateOnly(2027, 1, 14), IsFinal = isFinal });

        var last = Draw(recap).Find("main").LastElementChild!;

        Assert.Equal(("stamp", says), (last.ClassName, Words(last)));
    }
}
