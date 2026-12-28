using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SkylineWordsTests : ComponentTestBase
{
    private readonly SkylineNights _nights = new();

    private SkylineWords Words(SkylineNights? nights = null) => new(Services.GetRequiredService<IStringLocalizer>(), (nights ?? _nights).Skyline);

    private string TitleOfTheLatest() => Words().TitleOf(_nights.Skyline.Latest!);

    [Theory]
    [Trait("Verifies", "SESSION-026")]
    [InlineData(2, 1, 1, "2 new passes", "4 plays", "1 better score")]
    [InlineData(1, 0, 0, "1 new pass", "1 play")]
    [InlineData(1, 2, 0, "1 new pass", "3 plays", "2 better scores")]
    [InlineData(0, 4, 3, "4 better scores", "7 plays")]
    [InlineData(0, 1, 0, "1 better score", "1 play")]
    [InlineData(0, 0, 3, "3 plays")]
    [InlineData(0, 0, 1, "1 play")]
    public void TheHeadlineIsTheBiggestThingAndTheFactsSayTheRest(int fresh, int better, int broken, string headline, params string[] facts)
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Single, 15));
        var passed = _nights.Charts[0];
        _nights.Night(At(8, 25), [.. _nights.New(ChartType.Single, 16, fresh), .. Enumerable.Repeat(Better(passed), better), .. Enumerable.Range(0, broken).SelectMany(_ => _nights.Broken(ChartType.Single, 20))]);

        var latest = _nights.Skyline.Latest!;

        Assert.Equal(headline, Words().HeadlineOf(latest));
        Assert.Equal(facts, Words().FactsOf(latest).Select(fact => string.Format(fact.Words, fact.Many)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-026")]
    public void TheFirstSessionOnTheMixHasTheFirstPassesUnlessThereWereSomeBefore()
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Single, 15, 1_068));
        Assert.Equal("The first 1,068 passes", Words().HeadlineOf(_nights.Skyline.Latest!));

        _nights.BeforeSessions(At(3, 2), _nights.New(ChartType.Single, 14));
        Assert.Equal("1,068 new passes", Words().HeadlineOf(_nights.Skyline.Latest!));
        Assert.Equal("1 new pass", Words().HeadlineOf(_nights.Skyline.Sessions[0]));
    }

    [Fact]
    [Trait("Verifies", "SESSION-026")]
    public void AnEveningThatEndsAfterMidnightIsTheDayItBegan()
    {
        _nights.Night(At(11, 21, 20, 20), [.. _nights.New(ChartType.Single, 15), New(_nights.Chart(ChartType.Single, 16)) with { After = 246 }]);

        Assert.Equal("Session 1, Sat 21 Nov", TitleOfTheLatest());
    }

    [Theory]
    [Trait("Verifies", "SESSION-026")]
    [InlineData(10, 10, 2, "Session 1, 10 to 12 Oct")]
    [InlineData(10, 30, 3, "Session 1, 30 Oct to 2 Nov")]
    public void SeveralEveningsAreTheFirstDayAndTheLast(int month, int day, int later, string title)
    {
        _nights.Night(At(month, day, 19), [.. _nights.New(ChartType.Single, 15), New(_nights.Chart(ChartType.Single, 16)) with { After = later * 24 * 60 }]);

        Assert.Equal(title, TitleOfTheLatest());
    }

    [Fact]
    [Trait("Verifies", "SESSION-026")]
    public void TwoEveningsOnOneDayAreThatDay()
    {
        _nights.Night(At(10, 10, 9), [.. _nights.New(ChartType.Single, 15), New(_nights.Chart(ChartType.Single, 16)) with { After = 10 * 60 }]);

        Assert.Equal("Session 1, Sat 10 Oct", TitleOfTheLatest());
    }

    [Theory]
    [Trait("Verifies", "LANG-010")]
    [InlineData("fr-FR", "mer. 25 nov.", "25 nov.")]
    [InlineData("it-IT", "mer 25 nov", "25 nov")]
    [InlineData("pt-BR", "qua., 25 de nov.", "25 de nov.")]
    [InlineData("es-MX", "mié, 25 nov", "25 nov")]
    [InlineData("ja-JP", "11月25日(水)", "11月25日")]
    [InlineData("ko-KR", "11월 25일 (수)", "11월 25일")]
    public void ADayIsWrittenAsTheLanguageWritesIt(string language, string withWeekday, string brief)
    {
        var was = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            Assert.Equal((withWeekday, brief), (SessionDays.WithItsWeekday(new DateOnly(2026, 11, 25)), SessionDays.Short(new DateOnly(2026, 11, 25))));
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }

    [Fact]
    [Trait("Verifies", "SESSION-029")]
    public void ABarSaysItsSessionItsDayAndItsPasses()
    {
        _nights.BeforeSessions(At(7, 17), _nights.New(ChartType.Single, 14, 15));
        _nights.Night(At(10, 14), _nights.New(ChartType.Single, 15, 11));
        _nights.Night(At(10, 16), _nights.New(ChartType.Single, 15));

        Assert.Equal(["Before sessions were kept, 17 Jul: 15 new passes", "Session 1, 14 Oct: 11 new passes", "Session 2, 16 Oct: 1 new pass"], _nights.Skyline.Sessions.Select(Words().BarOf));
    }

    [Theory]
    [Trait("Verifies", "SESSION-028")]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, "Singles: Singles up to 7 (to 7), Single 21 | Doubles: Doubles up to 7 (to 7), Double 21, Recap: Co-op (Recap: Co-op)")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "Singles: Singles up to 7 (to 7), Single 21 | Half-Doubles: Half-Doubles up to 7 (to 7), Half-Double 21, Recap: Co-op (Recap: Co-op)")]
    public void StreetsAndTowersAreCalledWhatTheMixCallsThem(MixEnum mix, ChartType doubles, string expected)
    {
        var nights = new SkylineNights(mix);
        nights.Night(At(8, 23), new[] { ChartType.Single, doubles }.SelectMany(type => new[] { 6, 7, 21 }.SelectMany(level => nights.New(type, level))).Concat(nights.New(ChartType.CoOp, 2)).Concat(nights.New(ChartType.CoOp, 3)).ToArray());

        Assert.Equal(expected, string.Join(" | ", Words(nights).Streets.Select(street => $"{street.Name}: {string.Join(", ", street.Towers.Select(tower => tower.Sign == null ? tower.Name : $"{tower.Name} ({tower.Sign})"))}")));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void ATowerOfOneFolderHasItsBubbleAndTheFewOfATypeTheTypesOwnLetter()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 14), .. _nights.New(ChartType.Single, 16), .. _nights.New(ChartType.Double, 18, 40), .. _nights.New(ChartType.CoOp, 2)]);

        var towers = Assert.Single(Words().Streets).Towers;

        Assert.Equal([("Singles", null, null), ("Double 18", 18, null), ("Co-op ×2", 2, null)], towers.Select(tower => (tower.Name, tower.Level, tower.Sign)));
    }

    [Theory]
    [Trait("Verifies", "SESSION-027")]
    [InlineData(17_739.63, "DIAMOND LV.4, 60 to LV.5")]
    [InlineData(17_909.8, "DIAMOND LV.5, 90 to RED BERYL LV.1")]
    [InlineData(17_999.7, "DIAMOND LV.5, 1 to RED BERYL LV.1")]
    [InlineData(9_880, "120 to BRONZE LV.1 (next grade)")]
    [InlineData(20_100, "ABYSS ABSOLUTE")]
    public void UnderPumbilityStandsItsLevelAndTheWayToTheNext(double pumbility, string expected)
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Single, 15));

        Assert.Equal(expected, Words().NoteOn(new SkylineNumber(NumberKind.Pumbility, pumbility) { Level = Phoenix2PumbilityLevel.From(MixEnum.Phoenix2, pumbility) }));
    }

    [Theory]
    [Trait("Verifies", "SESSION-027")]
    [InlineData(OfficialPumbilityBoardNames.Combined, "PUMBILITY board", "PUMBILITY board, 22 Nov")]
    [InlineData(OfficialPumbilityBoardNames.Singles, "Singles board", "Singles board, 22 Nov")]
    [InlineData(OfficialPumbilityBoardNames.Doubles, "Doubles board", "Doubles board, 22 Nov")]
    public void UnderThePlaceStandsItsBoardAndTheDayWhenItIsKnown(string board, string without, string with)
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Single, 15));
        var place = new SkylineNumber(NumberKind.World, 693) { Board = board };

        Assert.Equal((without, with), (Words().NoteOn(place), Words().NoteOn(place with { BoardOf = new DateTimeOffset(2026, 11, 22, 3, 0, 0, TimeSpan.Zero) })));
    }

    [Theory]
    [Trait("Verifies", "SESSION-027")]
    [InlineData(MixEnum.Phoenix2, "Doubles level")]
    [InlineData(MixEnum.Rise, "Half-Doubles level")]
    [InlineData(MixEnum.RiseArcade, "Doubles level")]
    public void ALevelIsCalledWhatTheMixCallsItsDoubles(MixEnum mix, string doubles)
    {
        var words = Words(new SkylineNights(mix));

        Assert.Equal(["Singles level", doubles], new[] { NumberKind.SinglesLevel, NumberKind.DoublesLevel }.Select(kind => words.LabelOf(new SkylineNumber(kind, 22))));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void UnderALevelStandsSinceWhenItHasBeenThere()
    {
        _nights.Night(At(8, 23), _nights.New(ChartType.Single, 15));
        var level = new SkylineNumber(NumberKind.SinglesLevel, 21.02) { Whole = 21 };

        Assert.Equal(["Competitive level (peers)", "Past 21, new on Phoenix 2", "Past 21 since 23 Aug"],
            new[] { level, level with { IsNewWhole = true }, level with { Since = _nights.Skyline.Latest } }.Select(each => Words().NoteOn(each)));
    }
}
