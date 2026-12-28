using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Year2026.Set;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapWholeSetTests : RecapTestBase
{
    private static readonly RecapPerson[] People = PeopleNamed("ALPHA", "BRAVO", "CHARLIE");

    private static readonly RecapSummary Yours = new(false)
    {
        Type = PlayerType2026.Hipster, Year = KindOfYear2026.TheMarathon, Badges = [Badge2026.PumpMashter, Badge2026.AWildNameAppeared],
        Achievements = new Dictionary<Achievement2026, Achieved>
        {
            [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 987_789), [Achievement2026.AndStayDown] = new(LogIn.Id, 3, null, null)
        }
    };

    private static readonly RecapSummary Theirs = new(false)
    {
        Type = PlayerType2026.Hipster, Badges = [Badge2026.PumpMashter],
        Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 912_219) }
    };

    private static readonly RecapShared Shared = new(1_146)
    {
        PlayersOnPhoenix2 = 718, PlayersOnRise = 28,
        PlayersOfEachType = Enum.GetValues<PlayerType2026>().ToDictionary(type => type, type => type == PlayerType2026.Hipster ? 34 : 40),
        PlayersOfEachKind = Enum.GetValues<KindOfYear2026>().ToDictionary(kind => kind, kind => kind == KindOfYear2026.TheRebuild ? 1_006 : 10),
        BadgeHolders = Enum.GetValues<Badge2026>().ToDictionary(badge => badge, badge => badge == Badge2026.PumpMashter ? 49 : 7),
        AchievementHolders = Enum.GetValues<Achievement2026>().ToDictionary(done => done, done => done switch
        {
            Achievement2026.AndStayDown => 1_000, Achievement2026.TacoCat => 12, Achievement2026.TheFullReportCard => 1, Achievement2026.OneOfOne => 2, _ => 90
        })
    };

    private static SeenRecap WithTheSet(bool isYours = true, Guid[]? known = null, RecapSummary? summary = null,
        IReadOnlyList<Proof>? did = null, params RecapPerson[] seen)
    {
        return SeenBy(Knowing(DeckOf() with { TheWholeSet = new WholeSetSlide { WhatYouDid = did ?? [] } },
            known ?? seen.Select(person => person.Id).ToArray()), isYours, seen) with
        {
            Shared = Shared, Summaries = seen.ToDictionary(person => person.Id, _ => Theirs).Append(new(PlayerOne, summary ?? Yours)).ToDictionary()
        };
    }

    private static SeenRecap WithAlphaHaving(RecapSummary summary)
    {
        var seen = WithTheSet(seen: People);
        return seen with { Summaries = new Dictionary<Guid, RecapSummary>(seen.Summaries) { [People[0].Id] = summary } };
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawSet(SeenRecap seen)
    {
        return Draw(Seen(seen, LogIn));
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void All115StandFromTheMostCommonToTheRarestAndEachOpensItsPage()
    {
        var deck = DrawSet(WithTheSet());
        var steps = deck.FindAll(".s.set .st");

        Assert.Equal(115, steps.Count);
        Assert.Equal(["The Rebuild", "And Stay Down"], steps.Take(2).Select(step => Words(step.QuerySelector("strong")!)));
        Assert.Equal("The Full Report Card", Words(steps[^1].QuerySelector("strong")!));
        var holders = steps.Select(step => int.Parse(step.GetAttribute("data-n")!)).ToArray();
        Assert.Equal(holders.OrderDescending(), holders);
        Assert.Equal(115, deck.FindAll(".s.set .ct").Count);
        Assert.Equal(115, deck.FindAll(".s.set .sc rect").Count);
        Assert.Equal(116, deck.FindAll(".s.set .sn").Count);
        Assert.All(steps, step =>
        {
            var page = Behind(deck, step.QuerySelector("button")!.GetAttribute("data-sheet")!);
            Assert.Equal((Words(step.QuerySelector("strong")!), Words(step.QuerySelector("em")!)), (Words(page.QuerySelector("h2")!), Words(page.QuerySelector(".th em")!)));
            Assert.Equal(step.GetAttribute("data-n"), LabelsIn(page).Single().Replace(",", string.Empty));
        });
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void TheirsAreLitAndCountedByKind()
    {
        var deck = DrawSet(WithTheSet());

        Assert.Equal(["And Stay Down", "Pump Mashter", "Hipster", "Taco Cat", "The Marathon", "A Wild PLAYERONE Appeared"],
            deck.FindAll(".s.set .st.me strong").Select(Words));
        Assert.Equal(6, deck.FindAll(".s.set .sc rect.y").Count);
        Assert.Equal(["6 of 115 are yours.", "Types: 1 of 16", "Kinds of year: 1 of 13", "Badges: 2 of 43", "Achievements: 2 of 43"],
            deck.FindAll(".s.set .hd p").Select(Words));
        Assert.Equal(["16 types", "13 kinds of year", "43 badges", "43 achievements"], deck.FindAll(".s.set .kinds button").Select(kind => kind.GetAttribute("aria-label")));
    }

    [Theory]
    [InlineData(0, "115 things to find.")]
    [InlineData(1, "3 of 115 are yours.")]
    [Trait("Verifies", "Y26-021")]
    public void ItCountsFromThreeUpTheTypeAndTheYearToo(int badges, string says)
    {
        var summary = new RecapSummary(false)
            { Type = PlayerType2026.Hipster, Year = KindOfYear2026.TheMarathon, Badges = Yours.Badges.Take(badges).ToArray() };

        Assert.Equal(says, Words(DrawSet(WithTheSet(summary: summary)).Find(".s.set .hd p")));
    }

    [Theory]
    [InlineData("Hipster", "of 634 players")]
    [InlineData("The Marathon", "of 1,126 players")]
    [InlineData("Pump Mashter", "of 718 players")]
    [InlineData("Taco Cat", "of 718 players")]
    [InlineData("Feet First", "of 28 Rise players")]
    [InlineData("Look, No Feet!", "of 28 Rise players")]
    [Trait("Verifies", "Y26-021")]
    public void HowManyThereCouldBeIsSaidOfEachKind(string name, string of)
    {
        var deck = DrawSet(WithTheSet());
        var steps = deck.FindAll(".s.set .st").ToArray();
        var at = Array.FindLastIndex(steps, step => Words(step.QuerySelector("strong")!) == name && Words(step.QuerySelector(".o small")!) != "Type" || (name == "Hipster" && Words(step.QuerySelector("strong")!) == name));

        Assert.Equal(of, Words(deck.FindAll(".s.set .ct")[at].QuerySelector("span")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void ASecondAccountIsCountedInWhereverAThingIsTold()
    {
        var seen = WithTheSet(summary: Yours with { IsSecondAccount = true });
        var deck = DrawSet(seen with
        {
            Deck = seen.Deck! with
            {
                TheWholeSet = new WholeSetSlide
                {
                    HoldersWithYou = new Holders(719, 28, new Dictionary<Badge2026, int> { [Badge2026.PumpMashter] = 50 },
                        new Dictionary<Achievement2026, int> { [Achievement2026.TacoCat] = 13 })
                }
            }
        });

        Assert.Equal(["50", "of 719 players"], new[] { LabelsIn(Behind(deck, "sh-thing-badge-PumpMashter")).Single(), Words(Behind(deck, "sh-thing-badge-PumpMashter").QuerySelector(".ct span")!) });
        Assert.Equal("13", deck.FindAll(".s.set .st").Single(step => Words(step.QuerySelector("strong")!) == "Taco Cat").GetAttribute("data-n"));
        Assert.Contains("50 of 719 players", Words(OpenedAsTheScriptDoes(deck, $"sh-who-{PlayerOne}")));
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-014")]
    public void WhoSitsThereIsWhomTheViewerMaySeeByANumberOfThisPageAlone()
    {
        var hidden = Guid.NewGuid();
        var deck = DrawSet(WithTheSet(isYours: false, known: [hidden, People[0].Id, People[1].Id], seen: People[..2]));

        Assert.Equal(["0", "1", "2"], deck.FindAll(".s.set .w").Select(person => person.GetAttribute("data-w")).Order());
        Assert.Equal(["PLAYERONE", "ALPHA", "BRAVO"], deck.FindAll(".s.set .w b").Select(Words));
        Assert.Equal("0 1 2", deck.FindAll(".s.set .st").Single(step => Words(step.QuerySelector("strong")!) == "Taco Cat").GetAttribute("data-who"));
        Assert.Equal("", deck.FindAll(".s.set .st").Single(step => Words(step.QuerySelector("strong")!) == "Grinder").GetAttribute("data-who"));
        Assert.DoesNotContain(hidden.ToString(), deck.Markup);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void EveryPictureWaitsUntilSomebodyGetsThere()
    {
        var deck = DrawSet(WithTheSet(seen: People));

        Assert.Equal(44, deck.FindAll(".s.set .bdg img").Count);
        Assert.All(deck.FindAll("img").Concat(deck.FindAll("template").SelectMany(page => ((IHtmlTemplateElement)page).Content.QuerySelectorAll("img"))),
            picture => Assert.Equal("lazy", picture.GetAttribute("loading")));
        Assert.Empty(deck.FindAll("image"));
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void APageSaysWhatItTakesHowManyHaveItAndWhoOfThoseTheyKnow()
    {
        var page = OpenedAsTheScriptDoes(DrawSet(WithTheSet(did: [new AchievementProof.TacoCat(987_789, LogIn.Id)], seen: People)), "sh-thing-achievement-TacoCat");

        Assert.Equal("Achievement", Words(page.QuerySelector(".th small")!));
        Assert.Equal("Your score reads the same backward.", Words(page.QuerySelector(".th em")!));
        Assert.Equal(["PLAYERONE 987,789 on Log In S20. Read it backward.", "ALPHA 912,219 on Log In S20. Read it backward.",
            "BRAVO 912,219 on Log In S20. Read it backward.", "CHARLIE 912,219 on Log In S20. Read it backward."], page.QuerySelectorAll(".pr > span:last-child").Select(PartByPart));
        Assert.Equal(("You know 3 of them.", "and 8 more"), (Words(page.QuerySelector("h3")!), Words(page.QuerySelector(".and")!)));
        Assert.Equal(8, page.QuerySelectorAll(".afar .folk").Length);
        Assert.Equal(People.Select(person => $"sh-who-{person.Id}").Prepend($"sh-who-{PlayerOne}"), page.QuerySelectorAll(".pr").Select(row => row.GetAttribute("data-sheet")));
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void EverybodyHasTheirOwnLineOnEveryAchievementAndNotOnTheOneTheirPageTellsAlone()
    {
        var deck = DrawSet(WithAlphaHaving(Theirs with
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
                { [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 912_219), [Achievement2026.AnyDayNow] = new(LogIn.Id, 14, null, 996_020) }
        }));

        Assert.Equal(["ALPHA 912,219 on Log In S20. Read it backward.", "BRAVO 912,219 on Log In S20. Read it backward.", "CHARLIE 912,219 on Log In S20. Read it backward."],
            OpenedAsTheScriptDoes(deck, "sh-thing-achievement-TacoCat").QuerySelectorAll(".pr:not(.me) > span:last-child").Select(PartByPart));
        Assert.Equal("ALPHA Log In S20: 14 plays, best 996,020.",
            PartByPart(OpenedAsTheScriptDoes(deck, "sh-thing-achievement-AnyDayNow").QuerySelector(".pr > span:last-child")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void NoAchievementAboutAChartLeavesItsChartOut()
    {
        var achievements = Enum.GetValues<Achievement2026>().ToDictionary(done => done, _ => new Achieved(LogIn.Id, 12, 40, 990_099));
        var deck = DrawSet(WithAlphaHaving(new RecapSummary(false) { Achievements = achievements }));

        var withoutALine = achievements.Keys
            .Where(done => OpenedAsTheScriptDoes(deck, $"sh-thing-achievement-{done}").QuerySelector(".pr:not(.me) p") == null);

        Assert.Equal(new HashSet<Achievement2026>
        {
            Achievement2026.DinnerForEight, Achievement2026.FullHouse, Achievement2026.NotOnMyWatch, Achievement2026.JustHoldOnToAllFighters,
            Achievement2026.OneOfOne, Achievement2026.FullDiscography, Achievement2026.Completionist, Achievement2026.StairwayToHeaven,
            Achievement2026.SpecialSnowflake, Achievement2026.YouKnowPumpItUpDoesntDoLampsRight
        }, withoutALine.ToHashSet());
    }

    public static readonly TheoryData<Proof, string, string> AboutSomethingElse = new()
    {
        { new BadgeProof.TheNationalAnthem(LogIn.Id, 9, 21), "badge-TheNationalAnthem", "Log In opened 9 of 21 sessions." },
        { new BadgeProof.FanClubPresident("Doin", 4.2), "badge-FanClubPresident", "Plays Doin 4.2 times as often as everybody else." },
        { new BadgeProof.OneFolderAtATime(ChartType.Single, 17, 34, 58), "badge-OneFolderAtATime", "S17: 34 of its 58 charts." },
        { new AchievementProof.FullDiscography("Doin", 12), "achievement-FullDiscography", "Every Doin song: all 12." },
        { new AchievementProof.Completionist(ChartType.Double, 20, 77, 80), "achievement-Completionist", "D20: 77 of 80 charts passed." },
        { new AchievementProof.StairwayToHeaven(14, 19), "achievement-StairwayToHeaven", "Level 14 to 19, one song at a time." },
        { new AchievementProof.SpecialSnowflake("[DRILL] EXPERT", .004), "achievement-SpecialSnowflake", "Holds [DRILL] EXPERT. 0.4% of players do." }
    };

    [Theory]
    [MemberData(nameof(AboutSomethingElse))]
    [Trait("Verifies", "Y26-022")]
    public void ASongAnArtistAFolderAndATitleAreNamedForOthersToo(Proof told, string thing, string says)
    {
        var deck = DrawSet(WithAlphaHaving(new RecapSummary(false)
        {
            Badges = told is BadgeProof badge ? [badge.Badge] : [],
            Achievements = told is AchievementProof achievement
                ? new Dictionary<Achievement2026, Achieved> { [Enum.Parse<Achievement2026>(achievement.GetType().Name)] = new(LogIn.Id, 6, null, null) }
                : new Dictionary<Achievement2026, Achieved>(),
            WhatNumbersDontTell = [told]
        }));

        Assert.Equal($"ALPHA {says}", PartByPart(OpenedAsTheScriptDoes(deck, $"sh-thing-{thing}").QuerySelector(".pr > span:last-child")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void HowSomebodyPlaysStaysInTheirOwnRecap()
    {
        var page = OpenedAsTheScriptDoes(DrawSet(WithTheSet(did: [new BadgeProof.PumpMashter(1.8, 1.1)], seen: People)), "sh-thing-badge-PumpMashter");

        Assert.NotNull(page.QuerySelector(".pr.me p"));
        Assert.Empty(page.QuerySelectorAll(".pr:not(.me) p"));
    }

    [Theory]
    [InlineData(Achievement2026.TheLastStand)]
    [InlineData(Achievement2026.OneSmallStep)]
    [Trait("Verifies", "Y26-022")]
    public void WhatTheDeckHasNoLineForNamesItsChartOnTheirOwnPageToo(Achievement2026 achievement)
    {
        var deck = DrawSet(WithTheSet(summary: Yours with
        {
            Achievements = new Dictionary<Achievement2026, Achieved> { [achievement] = new(LogIn.Id, 3, null, null) }
        }));

        Assert.Equal("Log In S20.", Words(OpenedAsTheScriptDoes(deck, $"sh-thing-achievement-{achievement}").QuerySelector(".pr.me p")!));
    }

    [Theory]
    [InlineData("sh-thing-achievement-AndStayDown", true, "Nobody else you know. Yet. and 999 more")]
    [InlineData("sh-thing-achievement-AndStayDown", false, "and 999 more")]
    [InlineData("sh-thing-achievement-OneOfOne", true, "Nobody you know. Yet. Who has it")]
    [InlineData("sh-thing-achievement-OneOfOne", false, "Who has it")]
    [InlineData("sh-thing-badge-PumpMashter", false, "and 47 more")]
    [Trait("Verifies", "Y26-022")]
    public void OnlyThePlayerReadsHowManyTheyKnow(string sheet, bool isYours, string says)
    {
        var page = Behind(DrawSet(WithTheSet(isYours: isYours, seen: sheet.StartsWith("sh-thing-badge") ? People[..1] : [])), sheet);

        Assert.Equal(says, string.Join(' ', page.QuerySelectorAll("h3, .and").Select(Words)).Trim());
    }

    private static SeenRecap WithEverybody(bool isYours, bool isTheirs, int known)
    {
        var people = PeopleNamed("zulu", "MIKE", "ALPHA", "Bravo");
        return SeenBy(Knowing(DeckOf() with { TheWholeSet = new WholeSetSlide { WhatYouDid = isTheirs ? [new AchievementProof.TacoCat(987_789, LogIn.Id)] : [] } },
            people[..known].Select(person => person.Id).ToArray()), isYours, people) with
        {
            Shared = Shared,
            Summaries = people.ToDictionary(person => person.Id, person => person.Name == "MIKE" && known < 2 ? new RecapSummary(false) : Theirs)
                .Append(new(PlayerOne, isTheirs ? Yours : new RecapSummary(false))).ToDictionary()
        };
    }

    [Theory]
    [InlineData(true, true, 2, "You know 2 of them. | and 9 more | 7 private", "zulu MIKE ALPHA Bravo")]
    [InlineData(true, true, 0, "Nobody else you know. Yet. | and 11 more | 8 private", "ALPHA Bravo zulu")]
    [InlineData(true, false, 0, "Nobody you know. Yet. | Who has it | 9 private", "ALPHA Bravo zulu")]
    [InlineData(false, false, 1, "and 11 more | 9 private", "zulu ALPHA Bravo")]
    [InlineData(false, false, 0, "Who has it | 9 private", "ALPHA Bravo zulu")]
    [Trait("Verifies", "Y26-022")]
    [Trait("Verifies", "DECK-030")]
    public void WholeAThingsPageNamesEverybodyWhoHasItTheKnownOnesFirstAndCountsThePrivateOnes(bool isYours, bool isTheirs, int known, string says, string names)
    {
        const string sheet = "sh-thing-achievement-TacoCat";
        var seen = WithEverybody(isYours, isTheirs, known);

        var page = OpenedAsTheScriptDoes(AskFor(sheet, seen, LogIn), sheet);

        Assert.Equal(says, string.Join(" | ", page.QuerySelectorAll("[data-list] h3, [data-list] .and").Select(Words).Where(words => words.Length > 0)));
        Assert.Equal(names, string.Join(' ', page.QuerySelectorAll(".pr:not(.me) [data-own] > b").Select(Words)));
        Assert.All(page.QuerySelectorAll(".pr:not(.me) p"), line => Assert.Equal("912,219 on Log In S20. Read it backward.", Words(line)));
        Assert.Equal(int.Parse(says.Split(" | ")[^1].Split(' ')[0]), page.QuerySelectorAll(".afar .folk").Length);
        Assert.Equal(sheet, Behind(DrawSet(seen), sheet).QuerySelector("[data-list] button.opens")!.GetAttribute("data-whole"));
        Assert.Empty(page.QuerySelectorAll("button.opens"));
    }

    [Fact]
    [Trait("Verifies", "DECK-030")]
    [Trait("Verifies", "Y26FLAG-009")]
    public void SomebodyWhoIsntOnThePageHasOneOfTheirOwnWithEverythingItTakes()
    {
        var seen = WithEverybody(true, true, 0);
        var stranger = seen.People.Values.Single(person => person.Name == "ALPHA");
        var sheet = $"sh-who-{stranger.Id}";

        var page = OpenedAsTheScriptDoes(AskFor(sheet, seen, LogIn), sheet);

        Assert.Equal("ALPHA", Words(page.QuerySelector("h2")!));
        Assert.Equal(["Pump Mashter", "Taco Cat"], page.QuerySelectorAll(".first li b").Select(Words).Order());
        Assert.NotNull(page.QuerySelector(".two .you"));
        Assert.Empty(AskFor($"sh-who-{Guid.NewGuid()}", seen, LogIn).FindAll("template"));
        Assert.Empty(AskFor("sh-nothing", seen, LogIn).FindAll("template"));
    }

    [Theory]
    [InlineData(true, "On a pad 8 of 11 Saturdays.")]
    [InlineData(false, null)]
    [Trait("Verifies", "Y26-022")]
    public void OnWhichDaysTheyPlayIsNobodyElsesBusiness(bool isYours, string? says)
    {
        var deck = DrawSet(WithTheSet(isYours: isYours, summary: Yours with { Badges = [Badge2026.CantItsThursday] },
            did: [new BadgeProof.CantItsThursday([new SetDay(8, 11, DayOfWeek.Saturday)])]));

        Assert.Equal(says, OpenedAsTheScriptDoes(deck, "sh-thing-badge-CantItsThursday").QuerySelector(".pr p") is { } line ? Words(line) : null);
    }

    [Fact]
    [Trait("Verifies", "Y26-022")]
    public void EveryProofHasALineOnThePageOfWhatItProves()
    {
        var proofs = EveryRecord<BadgeProof>().Cast<Proof>().Concat(EveryRecord<AchievementProof>()).ToArray();
        var deck = DrawSet(WithTheSet(did: proofs, summary: Yours with
        {
            Badges = Enum.GetValues<Badge2026>(),
            Achievements = Enum.GetValues<Achievement2026>().ToDictionary(done => done, _ => new Achieved(null, null, null, null))
        }));

        var told = deck.FindAll(".s.set .st.me button").Select(step => Behind(deck, step.GetAttribute("data-sheet")!))
            .Count(page => page.QuerySelector(".pp p:not(.and)") is { } line && Words(line).Length > 0);

        Assert.Equal(proofs.Length, told);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void TheHallHasASeatForEverybodyOnEveryScreen()
    {
        foreach (var (players, onPhoenix2) in new[] { (1_147, 720), (9, 4), (0, 0), (4_000, 3_900) })
        {
            var hall = new Hall(players, onPhoenix2);
            var screens = hall.Styles.Split("@media")[1..];

            Assert.Equal(5, screens.Length);
            Assert.All(screens, screen =>
            {
                var rows = Regex.Matches(screen, @"nth-child\((\d+)\)\{--r:\d+;--f:(\d+);--c:(\d+);--d:([\d.]+);--y:(-?[\d.]+)");
                Assert.True(int.Parse(rows[^1].Groups[2].Value) + int.Parse(rows[^1].Groups[3].Value) >= players);
                Assert.True(rows.Count <= hall.Rows);
                Assert.Equal(Hall.Faces, Regex.Count(screen, @"\[data-q=""\d+""\]\{--x"));
                Assert.DoesNotContain("NaN", screen);
                Assert.All(rows.Take(3), row => Assert.InRange(double.Parse(row.Groups[5].Value, CultureInfo.InvariantCulture), 0, 100));
            });
        }
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void WhoeverHasThisOneAndTheLastOneKeepsTheirSeatAndYouSitInFront()
    {
        var seats = new SeatsInTheHall(PeopleNamed([.. Enumerable.Range(0, 14).Select(i => $"P{i}")]));

        Assert.Equal([0, 1, 2, 3, 4], seats.For([0, 1, 2, 3, 4]));
        Assert.Equal([5, 1, 6, 3], seats.For([1, 3, 5, 6]));
        Assert.Equal([0, 1], seats.For([0, 1]));
        Assert.Empty(seats.For([]));
        Assert.Equal(Enumerable.Range(0, 14), seats.For(Enumerable.Range(0, 14).ToArray()).Order());
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void ALongNameTakesTheSeatWithMoreRoom()
    {
        var seats = new SeatsInTheHall(PeopleNamed("YOU", "AL", "BO", "SOMEBODY WITH A LONG NAME", "DEE"));

        Assert.Equal([0, 3, 2, 1, 4], seats.For([0, 1, 2, 3, 4]));
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public void ANamesWidthIsKnownForEveryNumberOfLines()
    {
        var widths = NameOnAStep.WidthsOf("I Played 1948 D29");

        Assert.Equal(5, widths.Count);
        Assert.Equal(widths.OrderDescending(), widths);
        Assert.Equal(widths[3], widths[4]);
        Assert.Single(NameOnAStep.WidthsOf("Completionist").Distinct());
    }
}
