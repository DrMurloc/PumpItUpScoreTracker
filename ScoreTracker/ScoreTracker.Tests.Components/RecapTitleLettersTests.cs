using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Words;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapTitleLettersTests : RecapTestBase
{
    private const string InTheTitleFace = "h1, h2, h3, h4, .tt, .pad .go, .k, .rc-l, .br span, ol b, ol i, .grudge .you, "
        + ".under .tag, .crew .cloth, .sh-boards .kinds label, .sh-who .is b, .sh-who .ask em, .sh-who .song, "
        + ".set .kinds b, .set .hd p, .set .c b, .set small, .set strong, .sh-thing small, .and, .sh-fan .la, .sh-owes .f p, .sh-third th, "
        + ".sh-anyday li em, .known .v-place, .brought .said p:first-child, .empty .alt, .press > span, .numbers .un, .numbers .sgn b, .numbers .row b";
    private const string GivenByOthers = ".na, .v-person, .v-community, .v-song, .v-chart, .v-artist, small[data-fit]";

    private const string Country = "Chile";

    private static readonly Guid Crew = Guid.NewGuid();
    private static readonly Chart OnRise = ChartOn(MixEnum.Rise, "Dizzy Dance", ChartType.HalfDouble, 23);

    private static readonly RecapShared EveryBoard = new(1_146)
    {
        Flags = BoardsLedBy(Country), Communities = BoardsLedBy(Crew), CoOpsByPlayers = new Dictionary<int, int> { [2] = 144 }
    };

    private static readonly Regex Ours = new("[\u1100-\u11ff\u2e80-\u9fff\uac00-\ud7af\uff00-\uffef]");

    private static IReadOnlySet<Rune> LettersOf(string font)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "ScoreTracker.sln"))) folder = folder.Parent;
        return Woff2Letters.In(File.ReadAllBytes(Path.Combine(folder.FullName, "ScoreTracker", "wwwroot", "fonts", font)));
    }

    private static string TitleWordsIn(IElement title)
    {
        var words = (IElement)title.Clone();
        foreach (var given in words.QuerySelectorAll(GivenByOthers)) given.Remove();
        return RecapWords.WithoutMarks(words.TextContent);
    }

    private static IEnumerable<string> TitlesOf(IParentNode deck)
    {
        return deck.QuerySelectorAll(InTheTitleFace).Concat(deck.QuerySelectorAll("template")
                .SelectMany(page => ((IHtmlTemplateElement)page).Content.QuerySelectorAll(InTheTitleFace)))
            .Select(TitleWordsIn);
    }

    private string[] ReadAndLetGo(IRenderedFragment page)
    {
        var titles = TitlesOf(new HtmlParser().ParseDocument(page.Markup)).ToArray();
        DisposeComponents();
        return titles;
    }

    private static IEnumerable<RecapDeck> DecksWithEveryTitle()
    {
        var year = AYear(new WhatHappened.TheRebuild(199, 66, Array.Empty<SoFar>()), 103, PlayerTwo.Id);
        var habits = EveryRecord<BadgeProof>().Select(proof => new Habit(proof, .95)).ToArray();
        yield return DeckOf(new CoverSlide(new[] { MixEnum.Phoenix2 }, false), new GoodbyeSlide(415, null));
        yield return DeckOf(new CoverSlide(new[] { MixEnum.Rise }, true)) with { Year = year, Early = new EarlySlide() };
        yield return DeckOf() with
        {
            Year = year, Type = AType(PlayerType2026.PumpMashter, known: PlayerTwo.Id) with { Habits = habits },
            Card = new CardSlide(EveryRecord<Proof>().ToArray())
        };
        foreach (var deck in DecksAmongOthers().Concat(DecksOnRise()).Concat(DecksWithOlderMixes()).Concat(DecksOfEverybodyElse())) yield return deck;
        yield return DeckOf() with
        {
            Grudge = new GrudgeSlide(LogIn.Id, new[] { false, false, true }),
            CoOps = new CoOpSlide(new Dictionary<int, int> { [2] = 31 }) { Rung = 1, Rating = 412 }
        };
        yield return DeckOf() with { CoOps = new CoOpSlide(new Dictionary<int, int> { [2] = 31 }) };
        yield return Knowing(DeckOf() with { TheWholeSet = new WholeSetSlide() }, PlayerTwo.Id);
        foreach (var numbers in EveryYearInNumbers()) yield return DeckOf() with { Numbers = numbers };
        foreach (var door in RecapDoorsTests.WhatEachDoorSays)
            yield return DeckOf() with
            {
                More = new MoreSlide([(MoreDoor)door[0], new MoreDoor.WhereTheTimeWent(60, 15)]),
                InTheWorld = new InTheWorld([new PlaceOnAChart(1, LogIn.Id), new PlaceOnAChart(2, LogIn.Id)]) { OthersInFirst = 40, InFirstToo = [PlayerTwo.Id] }
            };
    }

    private static IEnumerable<NumbersSlide> EveryYearInNumbers()
    {
        MixInNumbers[] mixes = [.. new[] { MixEnum.Rise, MixEnum.XX, MixEnum.Prime, MixEnum.Prime2, MixEnum.Zero }.Select(mix => new MixInNumbers(mix, 30, 900, 90))];
        var full = new NumbersSlide(mixes, false)
        {
            Judged = new JudgedPlays(3, 900, 60, 20, 10, 10), LongestCombo = new LongestCombo(700, MixEnum.Phoenix2, LogIn.Id), Songs = 250, Passes = 2,
            Grades = new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.SSS] = 2 }, Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.FairGame] = 2 },
            Time = new TimeInNumbers(3, 1, 1) { Months = [new MonthInNumbers(7, 1), new MonthInNumbers(8, 2)] },
            Levels = new Dictionary<ChartType, IReadOnlyDictionary<int, int>> { [ChartType.Single] = new Dictionary<int, int> { [21] = 3 } }
        };
        yield return full;
        yield return full with { Mixes = mixes[..1], Songs = 1 };
        yield return new NumbersSlide([new MixInNumbers(MixEnum.Rise, 1, 1, 1)], true) { Songs = 1 };
    }

    private static IEnumerable<RecapDeck> DecksAmongOthers()
    {
        var others = Enum.GetValues<PlayerType2026>().Select(type => new Somebody(Guid.NewGuid(), type))
            .Append(new Somebody(Guid.NewGuid(), null)).Append(new Somebody(PlayerTwo.Id, PlayerType2026.Hipster)).ToArray();
        var flag = new FlagSlide(Country, others, 3);
        var crew = new CommunitySlide(Crew, others, others.Length + 1);
        var year = AYear(new WhatHappened.TheRebuild(199, 66, Array.Empty<SoFar>()));
        foreach (var type in Enum.GetValues<PlayerType2026>())
            yield return DeckOf() with { Type = AType(type), Flag = flag, Communities = [crew with { NobodyDoesItMore = true }] };
        yield return DeckOf() with { Year = year, Flag = flag with { Known = 0 } };
        yield return DeckOf() with { Year = year, Communities = [crew] };
    }

    private static IEnumerable<RecapDeck> DecksOnRise()
    {
        var score = new ScoreOnRise(OnRise.Id, MixEnum.Rise, 912_345);
        var widest = new[] { new FeetAndHands(LogIn.Id, 990_000, 912_000) };
        return new[] { (7, 4, 12), (4, 7, 1), (5, 5, 0), (0, 0, 12), (0, 0, 1), (0, 0, 0) }.Select(played =>
        {
            var (feet, hands, topScores) = played;
            return DeckOf() with
            {
                Rise = new RiseSlide(69, 1, score)
                {
                    PlayedBothWays = new BothWays(feet + hands, feet, hands, widest, widest), TopScores = topScores,
                    HardestTopScores = Enumerable.Repeat(new TopScore(score, 3), Math.Min(topScores, 1)).ToArray()
                }
            };
        });
    }

    private static IEnumerable<RecapDeck> DecksWithOlderMixes()
    {
        var everyMix = OlderMixes.CameOutIn.Keys.Where(mix => mix is not (MixEnum.Phoenix or MixEnum.Phoenix2)).ToArray();
        var onlySome = new OlderMixesSlide(everyMix.Select((mix, i) => new SongsOfAMix(mix, i % 2)).ToArray());
        var ofADay = new TwoSongsOfADay(new DateOnly(2026, 8, 1), new SongOfAMix(LogIn.Id, MixEnum.FirstDanceFloor),
            new SongOfAMix(LogIn.Id, MixEnum.Phoenix2), 12);
        yield return DeckOf() with { OlderMixes = new OlderMixesSlide(everyMix.Select(mix => new SongsOfAMix(mix, 4)).ToArray()) };
        yield return DeckOf() with { OlderMixes = onlySome };
        yield return DeckOf() with { OlderMixes = onlySome with { TwoSongs = ofADay } };
    }

    private static IEnumerable<RecapDeck> DecksOfEverybodyElse()
    {
        var score = new ScoreOnAMix(MixEnum.Phoenix2, LogIn.Id, 931_000);
        var brought = new BroughtSlide(MixEnum.Phoenix2, 235) { Plays = 285, Since = new DateOnly(2026, 8, 3), Titles = 45 };
        yield return DeckOf() with
        {
            Hello = new HelloSlide(813, false), Brought = brought, Ahead = new AheadSlide(24, score, true), HardestPass = score, Next = WhatComesNext.Phoenix2,
            NameGotHereFirst = new NameGotHereFirstSlide([new WeekOnTheBoards(new DateOnly(2026, 9, 6), 36)]) { BestPlace = 11 }
        };
        yield return DeckOf() with
        {
            Brought = brought with { IsUndefeated = true, ChartsByName = [score], Plays = 1 }, Ahead = new AheadSlide(24, score, false),
            Next = WhatComesNext.ImportAfterEverySession
        };
        yield return DeckOf() with { Next = WhatComesNext.KeepTheWatcherOpen };
    }

    private static IEnumerable<OpenedRecap> PagesInPlaceOfARecap()
    {
        yield return Without(new InPlaceOfARecap.NothingOnRecord(new UsualImport(89, 72, 15)));
        yield return Without(new InPlaceOfARecap.OnItsWay());
        yield return Without(new InPlaceOfARecap.NothingThisYear(239, 6, new ScoreOnAMix(MixEnum.Phoenix, LogIn.Id, 960_200)));
        yield return Without(new InPlaceOfARecap.TooLate(120));
        yield return Without(new InPlaceOfARecap.SatThisOneOut());
        yield return Without(new InPlaceOfARecap.SatThisOneOut(), isSeenBySomebodySignedIn: false);
    }

    private static GroupBoards<T> BoardsLedBy<T>(T group) where T : notnull
    {
        return new GroupBoards<T>(18, Enum.GetValues<GroupBoard2026>().ToDictionary(board => board,
            _ => (IReadOnlyList<Standing<T>>)new[] { new Standing<T>(group, 1, .9) })) { EveryGroupIsTopThreeAtSomething = true };
    }

    private static IEnumerable<OpenedRecap> RecapsWithEveryTitle()
    {
        var years = Enum.GetValues<KindOfYear2026>();
        return DecksWithEveryTitle().Select((deck, i) => Seen(SeenBy(deck, true, PlayerTwo) with
        {
            Shared = EveryBoard, Communities = new Dictionary<Guid, string> { [Crew] = "Example Crew" },
            Summaries = new Dictionary<Guid, RecapSummary>
            {
                [PlayerTwo.Id] = new(false)
                {
                    Type = deck.Type?.Type ?? PlayerType2026.Hipster, Year = years[i % years.Length], Badges = Enum.GetValues<Badge2026>(),
                    Achievements = new Dictionary<Achievement2026, Achieved> { [Achievement2026.TacoCat] = new(LogIn.Id, null, null, 912_219) }
                }
            }
        }, [.. RecapDoorsTests.Charts, OnRise])).Concat(PagesInPlaceOfARecap());
    }

    private IRenderedFragment APageWithSomebodyPrivate()
    {
        var holders = new Dictionary<Achievement2026, int> { [Achievement2026.TacoCat] = 152 };
        return AskFor("sh-thing-achievement-TacoCat", SeenBy(DeckOf(), true) with { Shared = EveryBoard with { AchievementHolders = holders } });
    }

    [Theory]
    [InlineData("ko-KR", "recap-ko.woff2")]
    [InlineData("ja-JP", "recap-ja.woff2")]
    [Trait("Verifies", "DECK-017")]
    public void TheTitleLettersOfAKoreanAndAJapanesePageHoldEveryTitle(string language, string font)
    {
        In(language);
        var letters = LettersOf(font);
        var titles = RecapsWithEveryTitle().SelectMany(recap => ReadAndLetGo(Draw(recap))).Concat(ReadAndLetGo(APageWithSomebodyPrivate())).Distinct()
            .Where(words => Ours.IsMatch(words)).ToArray();

        Assert.True(titles.Length >= 250, $"only {titles.Length} titles to look at");
        Assert.True(letters.Count > 100, $"only {letters.Count} letters read from {font}");
        Assert.Empty(titles.SelectMany(words => words.EnumerateRunes().Where(letter =>
            Ours.IsMatch(letter.ToString()) && !letters.Contains(letter)).Select(letter => $"{letter} of {words}")));
    }
}
