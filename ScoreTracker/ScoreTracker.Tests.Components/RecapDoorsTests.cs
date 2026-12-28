using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Recaps.Year2026.Doors;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapDoorsTests : RecapTestBase
{
    private static readonly Chart Napalm = ChartOf("Napalm", ChartType.Double, 21);
    private static readonly Chart Slam = ChartOf("Slam", ChartType.Single, 12, string.Empty);
    private static readonly Chart Vook = ChartOf("Vook", ChartType.Single, 14);
    internal static readonly Chart[] Charts = [LogIn, Napalm, Slam, Vook];
    private static readonly DateOnly July = new(2026, 7, 20);

    private static readonly MoreDoor.WhereTheTimeWent TheTime = new(60, 15) { MinutesAtTheArcade = 3_612, MinutesOfSongs = 905 };

    private static readonly RecapShared Shared = new(1_146)
    {
        PlayersOnPhoenix2 = 718, CoOpsByPlayers = new Dictionary<int, int> { [2] = 115, [3] = 22, [4] = 6, [5] = 1 },
        AchievementHolders = new Dictionary<Achievement2026, int> { [Achievement2026.AnyDayNow] = 143, [Achievement2026.TacoCat] = 152 }
    };

    public static TheoryData<MoreDoor, string, string> WhatEachDoorSays => new()
    {
        { new MoreDoor.HardestPass(Napalm.Id, 901_204) { OfTheOtherType = new ScoreOnAChart(LogIn.Id, 955_000) }, "Hardest pass", "Napalm D21, 901,204." },
        {
            new MoreDoor.StuckInYourFeet(LogIn.Id, 9)
            {
                OtherSongs = [new ChartInSessions(Slam.Id, 11)], Charts = [new ChartInSessions(LogIn.Id, 7)], Months = [new SongOfAMonth(8, Vook.Id)]
            },
            "Stuck in Your Feet", "Log In, in nine sessions."
        },
        {
            new MoreDoor.BlameAndThankThesePeople("EXC", "BanYa")
            {
                TimesTheUsual = 3.3, Sessions = 12, StepArtists = [new ArtistInSessions("NIMGO", 10), new ArtistInSessions("EXC", 4)],
                SongArtists = [new ArtistInSessions("Doin", 9), new ArtistInSessions("BanYa", 7)]
            },
            "Blame These People, Thank These People", "EXC made the steps. BanYa made the songs."
        },
        {
            new MoreDoor.YourLoveLife([Song(PartInYourLife.TheEx, Vook, 3, 3), Song(PartInYourLife.NewCrush, LogIn, 4, 9)]),
            "Your love life", "The ex: Vook."
        },
        {
            new MoreDoor.YouVersusTheOldYou(12, 5, 7)
            {
                BeatenByTheMost = [new ThenAndNow(LogIn.Id, 901_000, 951_000), new ThenAndNow(Slam.Id, 901_000, 911_000)],
                StillStanding = [new ThenAndNow(Vook.Id, 990_000, 981_000)]
            },
            "You vs. the old you", "On 12 old charts: old you 5, new you 7."
        },
        {
            new MoreDoor.DancePartner(PlayerTwo.Id, 38, 7) { ChartsOfTheSongs = [LogIn.Id, Slam.Id], OnTheSameChart = 4, WonByYou = 3, WonByThem = 1 },
            "Dance Partner", "38 songs together, seven nights."
        },
        { new MoreDoor.WorldFamous(8, LogIn.Id), "World Famous", "8th in the world on Log In S20." },
        { TheTime, "Where the time went", "60 hours at the arcade, 15 with a song on." },
        {
            new MoreDoor.WhatYouPulledOff(new AchievementProof.TacoCat(969_969, LogIn.Id)), "What you pulled off",
            "Taco Cat. 969,969 on Log In S20. Read it backward."
        },
        {
            new MoreDoor.MoreThanMost("Doin", 2.6) { Plays = 25, Songs = [new ChartInSessions(Vook.Id, 4)] }, "More than most",
            "You play Doin 2.6 times as often as everybody else."
        },
        {
            new MoreDoor.MoreThanMost("Doin", 5.2) { Plays = 25, IsFanClubPresident = true }, "Fan Club President",
            "You play Doin 5.2 times as often as everybody else."
        },
        { new MoreDoor.OwesYouOne(Napalm.Id, 1_299) { Score = 998_000 }, "Owes You One", "Napalm D21. 1,299 notes, one Miss." },
        {
            new MoreDoor.ThirdCabinetsTheCharm(128) { Best = [new ThenAndNow(LogIn.Id, 990_000, 1_000_000), new ThenAndNow(Slam.Id, null, 912_000)] },
            "Third Cabinet’s the Charm", "128 charts passed on XX, Phoenix and Phoenix 2."
        },
        {
            new MoreDoor.WhosGotPlayer2(50) { PassedOnPhoenix2ByPlayers = new Dictionary<int, int> { [2] = 3 } }, "Who’s Got Player 2?",
            "You passed 50 co-ops on Phoenix. Phoenix 2 has 144 waiting."
        },
        { new MoreDoor.AnyDayNow(LogIn.Id, 12) { Best = 995_140 }, "Any Day Now", "Log In S20. 12 plays, no Perfect Game yet." }
    };

    private static SongInYourLife Song(PartInYourLife part, Chart song, int sessions, int days)
    {
        return new SongInYourLife(part, song.Id) { Plays = 4, Passes = 2, Sessions = sessions, FirstDay = July, LastDay = July.AddDays(days - 1) };
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawDoors(IReadOnlyList<MoreDoor> doors, bool isYours = true,
        RecapDeck? deck = null, IReadOnlyDictionary<Guid, RecapSummary>? summaries = null, params RecapPerson[] seen)
    {
        return Draw(Seen(SeenBy((deck ?? DeckOf()) with { More = new MoreSlide(doors) }, isYours, seen) with
        {
            Shared = Shared, Summaries = summaries ?? new Dictionary<Guid, RecapSummary>()
        }, Charts));
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public void AJapaneseNameInALineBreaksWhereItIsMarkedAndNowhereElse()
    {
        In("ja-JP");

        var deck = DrawDoors([new MoreDoor.WhatYouPulledOff(new AchievementProof.TacoCat(969_969, LogIn.Id)), TheTime]);

        Assert.Equal("このこ\u200bねこのこ", deck.Find(".more .v-label > bdi.kp").TextContent);
    }

    [Theory]
    [MemberData(nameof(WhatEachDoorSays))]
    [Trait("Verifies", "Y26-019")]
    [Trait("Verifies", "Y26-020")]
    public void EachDoorOpensOnWhatItsLineSays(MoreDoor door, string name, string line)
    {
        var deck = DrawDoors([door, door is MoreDoor.WhereTheTimeWent ? new MoreDoor.HardestPass(LogIn.Id, 1) : TheTime],
            deck: DeckOf() with { InTheWorld = new InTheWorld([new PlaceOnAChart(8, LogIn.Id)]) { Boards = 3, BoardsStillThere = 2 } }, seen: PlayerTwo);

        var button = deck.FindAll(".more .wall button")[0];
        Assert.Equal((name, line), (Words(button.QuerySelector(".tt")!), Words(button.QuerySelector(".tx")!)));
        Assert.NotNull(button.QuerySelector("svg.em use"));
        Assert.NotNull(deck.Find($"symbol{button.QuerySelector("svg.em use")!.GetAttribute("href")}"));

        var page = OpenedAsTheScriptDoes(deck, button.GetAttribute("data-sheet")!);
        Assert.Equal(name, page.QuerySelectorAll("h2").Length > 1
            ? string.Join(' ', page.QuerySelectorAll("h2").Select(Words))
            : Words(page.QuerySelector("h2")!));
        var told = $"{Words(page)} {string.Join(' ', LabelsIn(page))} {string.Join(' ', page.QuerySelectorAll("[style]").Select(e => e.GetAttribute("style")))}";
        Assert.All(button.QuerySelectorAll(".tx b.v").Select(Words), value => Assert.Contains(value, told));
    }

    [Theory]
    [MemberData(nameof(WhatEachDoorSays))]
    [Trait("Verifies", "Y26-019")]
    [Trait("Verifies", "DECK-008")]
    public void ARecapFromBeforeThatKnowsOnlyTheLineOfADoorStillOpens(MoreDoor door, string name, string line)
    {
        var constructor = door.GetType().GetConstructors().Single(c => c.GetParameters()[0].ParameterType != door.GetType());
        var lineAlone = (MoreDoor)constructor.Invoke(constructor.GetParameters().Select(p => door.GetType().GetProperty(p.Name!)!.GetValue(door)).ToArray());

        var deck = DrawDoors([lineAlone, new MoreDoor.WhereTheTimeWent(60, 15), new MoreDoor.HardestPass(LogIn.Id, 1)], seen: PlayerTwo);

        Assert.True(deck.FindAll(".wall button").Count >= 2, $"{name}: {line}");
        Assert.DoesNotContain("NaN", deck.Markup);
    }

    [Fact]
    [Trait("Verifies", "Y26-019")]
    public void TheDoorsStandInTheirOrderAndOneAloneIsNoSlide()
    {
        var deck = DrawDoors([new MoreDoor.HardestPass(Napalm.Id, 901_204), TheTime, new MoreDoor.OwesYouOne(LogIn.Id, 900)]);

        Assert.Equal(["sh-hard", "sh-time", "sh-owes"], deck.FindAll(".wall button").Select(door => door.GetAttribute("data-sheet")));
        Assert.Empty(DrawDoors([TheTime]).FindAll(".s.more"));
        Assert.Empty(Draw(Seen(DeckOf(), true)).FindAll(".s.more"));
    }

    [Fact]
    [Trait("Verifies", "Y26-019")]
    [Trait("Verifies", "DECK-008")]
    public void ADoorOnAChartThatHasLeftSinceIsNotThere()
    {
        var gone = Guid.NewGuid();
        var deck = DrawDoors(
        [
            new MoreDoor.HardestPass(gone, 1), new MoreDoor.YourLoveLife([Song(PartInYourLife.TheEx, Vook, 3, 3), new SongInYourLife(PartInYourLife.TheFling, gone)]),
            TheTime, new MoreDoor.WhatYouPulledOff(new AchievementProof.ACoolMillion(gone)), new MoreDoor.AnyDayNow(LogIn.Id, 5)
        ]);

        Assert.Equal(["Where the time went", "Any Day Now"], deck.FindAll(".wall .tt").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26-019")]
    public void EveryWallIsFullOnEveryScreen()
    {
        for (var doors = 2; doors <= 12; doors++)
        {
            var wide = Enumerable.Range(0, doors).Select(door => Regex.Matches(WallOfDoors.StyleOf(door, doors), @"--s(\w):([\d.]+);--e\w:(\d)")).ToArray();
            for (var screen = 0; screen < 4; screen++)
            {
                var (sum, rows) = (wide.Sum(door => double.Parse(door[screen].Groups[2].Value)), wide.Count(door => door[screen].Groups[3].Value == "1"));
                Assert.Equal(rows * 60, sum, 6);
                Assert.Contains($"--{wide[0][screen].Groups[1].Value}:{rows}", WallOfDoors.StyleOf(doors));
            }
        }
    }

    [Theory]
    [InlineData(true, "Nothing since July 22.")]
    [InlineData(false, "Nothing since July.")]
    [Trait("Verifies", "Y26-020")]
    public void OnlyThePlayerReadsOnWhichDayTheExLeft(bool isYours, string says)
    {
        var page = Behind(DrawDoors([new MoreDoor.YourLoveLife([Song(PartInYourLife.TheEx, Vook, 3, 3), Song(PartInYourLife.NewCrush, LogIn, 4, 9),
            Song(PartInYourLife.ItsComplicated, Slam, 2, 2), Song(PartInYourLife.TheFling, Napalm, 1, 1)]), TheTime], isYours), "sh-love");

        Assert.Equal([$"Three sessions together. {says}", "Four sessions in nine days.", "4 plays, 2 passes.", "Four plays in one session, then never again."],
            page.QuerySelectorAll(".d").Select(Words));
        Assert.Equal(4, page.QuerySelectorAll(".one .ar > svg[viewBox='0 0 100 100']").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void ACrushOfTwoWeeksIsCountedInWeeks()
    {
        var page = Behind(DrawDoors([new MoreDoor.YourLoveLife([Song(PartInYourLife.NewCrush, LogIn, 4, 14), Song(PartInYourLife.NewCrush, Vook, 4, 13)]), TheTime]), "sh-love");

        Assert.Equal(["Four sessions in two weeks.", "Four sessions in 13 days."], page.QuerySelectorAll(".d").Select(Words));
    }

    [Theory]
    [InlineData(38, 4, 3, 1, "Four times on the same chart. You won three.")]
    [InlineData(38, 7, 3, 1, "Seven times on the same chart. You won three.")]
    [InlineData(38, 7, 0, 0, "Seven times on the same chart.")]
    [InlineData(4, 4, 4, 0, "You won all four.")]
    [InlineData(4, 4, 3, 0, "You won three.")]
    [InlineData(4, 4, 1, 3, "You let them win three.")]
    [InlineData(9, 9, 0, 9, "You let them win all nine.")]
    [InlineData(9, 9, 0, 8, "You let them win eight.")]
    [InlineData(4, 4, 2, 2, "Dead even: two each.")]
    [InlineData(38, 1, 1, 0, null)]
    [InlineData(4, 4, 0, 0, null)]
    [Trait("Verifies", "Y26-020")]
    public void WhoDancedBetterIsToldWhereItWasTheSameChart(int songs, int onTheSameChart, int you, int they, string? says)
    {
        var page = Behind(DrawDoors([new MoreDoor.DancePartner(PlayerTwo.Id, songs, 1)
            { OnTheSameChart = onTheSameChart, WonByYou = you, WonByThem = they }, TheTime], seen: PlayerTwo), "sh-dance");

        Assert.Equal(says, page.QuerySelectorAll(".tx p").Skip(2).Select(Words).SingleOrDefault());
        Assert.Equal(songs, page.QuerySelectorAll(".floor path").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-014")]
    public void APartnerTheVisitorMayNotSeeHasNoNameNoFaceAndNoScore()
    {
        var deck = DrawDoors([new MoreDoor.DancePartner(PlayerTwo.Id, 38, 7) { ChartsOfTheSongs = [LogIn.Id], OnTheSameChart = 4, WonByYou = 3, WonByThem = 1 }, TheTime], false);
        var page = Behind(deck, "sh-dance");

        Assert.Equal(["38 songs together, seven nights.", "You finished them in the same second."], page.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal(["Log In"], page.QuerySelectorAll(".six li").Select(Words));
        Assert.Single(page.QuerySelectorAll(".face"));
        Assert.Empty(page.QuerySelectorAll("button[data-sheet]"));
        Assert.DoesNotContain(PlayerTwo.Id.ToString(), deck.Markup);
    }

    [Theory]
    [InlineData(0, 3, 2, "That place is all yours. Your name went up on three of the world’s boards. Two still have it.")]
    [InlineData(1, 1, 1, "You share that place with one other player. One of the world’s boards carries your name.")]
    [InlineData(40, 9, 0, "You share that place with 40 others. Your name went up on nine of the world’s boards.")]
    [InlineData(null, 7, 7, "Seven of the world’s boards carry your name.")]
    [Trait("Verifies", "Y26-020")]
    public void HowManyShareAFirstPlaceAndHowManyBoardsKeptTheNameIsTold(int? others, int boards, int still, string says)
    {
        var world = new InTheWorld([new PlaceOnAChart(others == null ? 8 : 1, LogIn.Id)]) { Boards = boards, BoardsStillThere = still, OthersInFirst = others };

        var page = Behind(DrawDoors([new MoreDoor.WorldFamous(others == null ? 8 : 1, LogIn.Id), TheTime], deck: DeckOf() with { InTheWorld = world }), "sh-world");

        Assert.Equal(says, string.Join(' ', page.QuerySelectorAll(".foot p").Select(Words)));
        Assert.Equal(others > 8, page.QuerySelector(".crowd") != null);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-014")]
    public void WhoSharesTheTopIsNamedAsFarAsTheViewerMaySeeThemAndCountedOtherwise()
    {
        var people = PeopleNamed("ALPHA", "BRAVO", "CHARLIE");
        var hidden = Guid.NewGuid();
        var world = new InTheWorld([new PlaceOnAChart(1, LogIn.Id), new PlaceOnAChart(4, Napalm.Id), new PlaceOnAChart(9, Guid.NewGuid())])
            { Boards = 3, BoardsStillThere = 3, OthersInFirst = 7, InFirstToo = [people[0].Id, hidden, people[1].Id, people[2].Id] };

        var deck = DrawDoors([new MoreDoor.WorldFamous(1, LogIn.Id), TheTime], false, DeckOf() with { InTheWorld = world }, seen: people);
        var page = Behind(deck, "sh-world");

        Assert.Equal(["ALPHA", "BRAVO", "CHARLIE"], page.QuerySelectorAll(".with li button b").Select(Words));
        Assert.Equal(("and 4 more", "sh-world"), (Words(page.QuerySelector(".with button.and")!), page.QuerySelector(".with button.and")!.GetAttribute("data-whole")));
        Assert.Equal((4, 7), (page.QuerySelectorAll(".far").Length, page.QuerySelectorAll(".up:not(.you)").Length));
        Assert.Equal(["Napalm 4th"], page.QuerySelectorAll(".ls li").Select(PartByPart));
        Assert.DoesNotContain(hidden.ToString(), deck.Markup);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void HoweverManyTheyKnowUpThereOnlyAsManyStandInFullAsThereIsRoomFor()
    {
        var people = PeopleNamed([.. Enumerable.Range(0, 26).Select(i => $"P{i}")]);
        var world = new InTheWorld([new PlaceOnAChart(1, LogIn.Id)]) { Boards = 3, BoardsStillThere = 3, OthersInFirst = 170, InFirstToo = people.Select(person => person.Id).ToArray() };

        var page = Behind(DrawDoors([new MoreDoor.WorldFamous(1, LogIn.Id), TheTime], deck: DeckOf() with { InTheWorld = world }, seen: people), "sh-world");

        Assert.Equal((8, 26), (page.QuerySelectorAll(".up:not(.you)").Length, page.QuerySelectorAll(".with li button").Length));
        Assert.Equal(162, page.QuerySelectorAll(".crowd g > g:last-child path:last-child").Sum(row => row.GetAttribute("d")!.Count(letter => letter == 'M')));
        Assert.DoesNotContain("NaN", page.InnerHtml);
    }

    [Theory]
    [InlineData(1, 1, false, null)]
    [InlineData(2, 2, false, null)]
    [InlineData(2, 1, true, "and 1 more")]
    [InlineData(3, 3, true, null)]
    [InlineData(5, 0, true, "5 players")]
    [InlineData(1, 0, true, "1 player")]
    [Trait("Verifies", "Y26-020")]
    public void OneOrTwoStandWithTheirNamesOnTheGlobeWhenThatIsEverybodyAndOtherwiseTheresAList(int others, int seen, bool isAList, string? more)
    {
        var people = PeopleNamed("ALPHA", "BRAVO", "CHARLIE")[..seen];
        var world = new InTheWorld([new PlaceOnAChart(1, LogIn.Id)]) { Boards = 3, BoardsStillThere = 3, OthersInFirst = others, InFirstToo = people.Select(person => person.Id).ToArray() };

        var page = Behind(DrawDoors([new MoreDoor.WorldFamous(1, LogIn.Id), TheTime], deck: DeckOf() with { InTheWorld = world }, seen: people), "sh-world");

        Assert.Equal(people.Select(person => person.Name), page.QuerySelectorAll(isAList ? ".with li b" : ".up b").Select(Words).Order());
        Assert.Equal((isAList, more), (page.QuerySelector(".with") != null, page.QuerySelector(".with .and") is { } and ? Words(and) : null));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-030")]
    public void TheRestOfAFirstPlaceIsNamedAsOnTheOfficialBoardAndOpensNoPage()
    {
        var people = PeopleNamed("ALPHA", "BRAVO", "CHARLIE");
        var seen = SeenBy(DeckOf() with
        {
            InTheWorld = new InTheWorld([new PlaceOnAChart(1, LogIn.Id)]) { Boards = 3, BoardsStillThere = 3, OthersInFirst = 5, InFirstToo = people.Select(person => person.Id).ToArray() }
        }, true, people) with { NamesInFirst = [RecapPerson.OnABoard("DELTA#1234", new Uri("https://piuimages.arroweclip.se/avatars/p2/delta.png")), RecapPerson.OnABoard("ECHO", null)] };

        var list = Behind(AskFor("sh-world", seen, Charts), "sh-world").QuerySelector("[data-list]")!;

        Assert.Equal(["ALPHA", "BRAVO", "CHARLIE", "DELTA", "ECHO"], list.QuerySelectorAll("li b").Select(Words));
        Assert.Equal(3, list.QuerySelectorAll("button[data-sheet]").Length);
        Assert.Equal("and 2 more", Words(Assert.Single(list.QuerySelectorAll(".and"))));
        Assert.Equal("https://piuimages.arroweclip.se/small/avatars/delta.webp", list.QuerySelectorAll("img").Single().GetAttribute("src"));
        Assert.DoesNotContain(Guid.Empty.ToString(), list.InnerHtml);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-030")]
    public void EverybodyElseWithAnyDayNowComesWithTheirChartBehindTheOnesTheyKnow()
    {
        var people = PeopleNamed("ZULU", "ALPHA", "BRAVO");
        var deck = Knowing(DeckOf() with { More = new MoreSlide([new MoreDoor.AnyDayNow(LogIn.Id, 12) { Best = 995_140 }, TheTime]) }, people[0].Id);
        var seen = SeenBy(deck, true, people) with
        {
            Shared = Shared, Summaries = people.Append(new RecapPerson(PlayerOne, "PLAYERONE", null)).ToDictionary(person => person.Id, person => new RecapSummary(false)
                { Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.AnyDayNow] = new(Slam.Id, 7, null, 996_000) } })
        };

        var list = Behind(Draw(Seen(seen, Charts)), "sh-anyday").QuerySelector("[data-list]")!;
        Assert.Equal(["ZULU Slam S12 7 plays, best 996,000."], list.QuerySelectorAll("li button > span:last-child").Select(PartByPart));
        Assert.Equal("and 141 more", Words(list.QuerySelector("button.and")!));

        var whole = OpenedAsTheScriptDoes(AskFor("sh-anyday", seen, Charts), "sh-anyday").QuerySelector("[data-list]")!;
        Assert.Equal(["ZULU", "ALPHA", "BRAVO"], whole.QuerySelectorAll("li button > span:last-child > b").Select(Words));
        Assert.Equal(["and 141 more", "139 private"], whole.QuerySelectorAll("p.and").Select(Words));
        Assert.Equal(139, whole.QuerySelectorAll(".afar .folk").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    [Trait("Verifies", "Y26-020")]
    public void TheCardsPlaceInTheWorldOpensTheSamePageWithoutADoor()
    {
        var deck = Draw(Seen(SeenBy(DeckOf() with
        {
            Year = AYear(new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>())),
            Card = new CardSlide([new PlainProof.PlaceInTheWorld(3, LogIn.Id), new PlainProof.HardestPass(Napalm.Id, 901_204)]),
            InTheWorld = new InTheWorld([new PlaceOnAChart(3, LogIn.Id)]) { Boards = 1, BoardsStillThere = 1 }
        }, true), Charts));

        Assert.Equal("sh-world", Assert.Single(deck.FindAll(".card .pf button.row")).GetAttribute("data-sheet"));
        Assert.Equal("3rd in the world on Log In S20.", Words(Behind(deck, "sh-world").QuerySelector(".said")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void WhoToAskForAPlayerTwoIsWhoHasTheMostCompanyFirst()
    {
        var people = PeopleNamed("ALPHA", "BRAVO", "CHARLIE");
        var deck = DrawDoors([new MoreDoor.WhosGotPlayer2(50), TheTime], deck: Knowing(DeckOf(), people.Select(person => person.Id).ToArray()),
            summaries: new Dictionary<Guid, RecapSummary>
            {
                [people[0].Id] = new(false) { Type = PlayerType2026.PartyPlayer }, [people[1].Id] = new(false) { Type = PlayerType2026.Hipster },
                [people[2].Id] = new(false) { Type = PlayerType2026.PartyPlayer, Badges = [Badge2026.EverybodysPlayerTwo] }
            }, seen: people);

        Assert.Equal(["CHARLIE Everybody’s Player Two", "ALPHA Party Player"], Behind(deck, "sh-coops").QuerySelectorAll(".ask button > span:last-child").Select(PartByPart));
        Assert.Equal(["115", "22", "6", "1"], Behind(deck, "sh-coops").QuerySelectorAll("li > b").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public void WhateverElseTheyPulledOffIsToldTheRarestFirstAndNothingIsLeftOut()
    {
        var done = new AchievementProof[]
        {
            new AchievementProof.TacoCat(969_969, LogIn.Id), new AchievementProof.HandHolders(LogIn.Id), new AchievementProof.AnyDayNow(LogIn.Id, 5, 996_000),
            new AchievementProof.ACoolMillion(LogIn.Id), new AchievementProof.AndStayDown(LogIn.Id, 1), new AchievementProof.IllBeBack(Guid.NewGuid(), 40),
            new AchievementProof.RoundEleven(LogIn.Id, 12), new AchievementProof.GrandMashter(3), new AchievementProof.TitleHunter(.3), new AchievementProof.NewShoes(5),
            new AchievementProof.TheFullReportCard(), new AchievementProof.StairwayToHeaven(3, 9)
        };
        var page = Behind(DrawDoors([new MoreDoor.WhatYouPulledOff(done[1]), TheTime], deck: DeckOf() with { TheWholeSet = new WholeSetSlide { WhatYouDid = done } }), "sh-feat");

        Assert.Equal("Hand Holders", Words(page.QuerySelector(".cd h3")!));
        Assert.Equal(9, page.QuerySelectorAll("li button").Length);
        Assert.DoesNotContain(" more", Words(page));
        Assert.DoesNotContain("Any Day Now", Words(page));
    }
}
