using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WhatIsReadForARecapTests : RecapSagaTestBase
{
    [Fact]
    [Trait("Verifies", "Y26-023")]
    public async Task ScoresOnAnOlderMixAreInTheYearsNumbersWhenTheyAreFromTheYear()
    {
        _records.Add(new KeptRecord(PlayerOne, MixEnum.XX, _chart.Id, 80_000_000, null, false, Played));
        _records.Add(new KeptRecord(PlayerOne, MixEnum.XX, Guid.NewGuid(), null, null, false, Played));
        _records.Add(new KeptRecord(PlayerOne, MixEnum.Prime2, _chart.Id, null, null, false, Played.AddYears(-3)));

        await WorkEverybodyOut();

        Assert.Equal([new MixInNumbers(MixEnum.Phoenix2, 1, 0, 2), new MixInNumbers(MixEnum.XX, 1, 0, 2)], _saved[PlayerOne].Recap.Deck.Numbers!.Mixes);
        Assert.Equal(950_000, _saved[PlayerOne].Recap.Deck.Numbers!.Points);
        _charts.Verify(c => c.GetCharts(MixEnum.Prime2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-003")]
    [Trait("Verifies", "Y26OTHER-004")]
    [Trait("Verifies", "Y26OTHER-005")]
    public async Task SomebodyNewIsWelcomedWithTheirPlaceAtTheDoorTheBoardsAndTheirTitles()
    {
        var onPhoenix = Guid.NewGuid();
        var (july, titles) = (new DateTimeOffset(2026, 7, 20, 9, 0, 0, TimeSpan.Zero), PhoenixTitleList.BuildList().Take(6).Select(title => title.Name));
        _plays.Add(new PlayBuilder().By(onPhoenix).Playing(MixEnum.Phoenix).On(_chart).At(Played));
        _firstSeen[Guid.NewGuid()] = july.AddYears(-1);
        _firstSeen[PlayerTwo] = _firstSeen[Guid.NewGuid()] = july;
        _firstSeen[PlayerOne] = july.AddMinutes(1);
        _firstSeen[onPhoenix] = july.AddDays(2);
        _imports.Add(new OfficialImportRun(PlayerOne, Played));
        _weeksOnBoards.AddRange([new WeekOnBoards(PlayerOne, Played.AddDays(-3), 11, 48), new WeekOnBoards(PlayerTwo, Played.AddDays(-3), 30, 7)]);
        _titlesOnPhoenix.AddRange(titles.Select(title => new TitleAchievedRecord(onPhoenix, title, ParagonLevel.None)));

        await WorkEverybodyOut();

        var deck = _saved[PlayerOne].Recap.Deck;
        Assert.Equal((4, 11, 48), (deck.Hello!.Place, Assert.Single(deck.NameGotHereFirst!.Weeks).Boards, deck.NameGotHereFirst.BestPlace));
        Assert.Equal(2, _saved[PlayerTwo].Recap.Deck.Hello!.Place);
        Assert.Null(_saved[PlayerTwo].Recap.Deck.NameGotHereFirst);
        Assert.Equal((5, 6), (_saved[onPhoenix].Recap.Deck.Hello!.Place, _saved[onPhoenix].Recap.Deck.Brought!.Titles));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "Y26TYPE-008")]
    [Trait("Verifies", "Y26TYPE-018")]
    public async Task ATypeAndAKindOfYearThatStillHoldStayUntilTheRulesChange()
    {
        for (var i = 0; i < 50; i++)
        {
            var play = new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(7 + i / 40).AddMinutes(4 * i));
            _plays.Add(i < 8 ? play.Broken() : play);
        }

        await WorkEverybodyOut();
        var chosen = _saved[PlayerOne].Recap.Summary;
        Assert.Equal((PlayerType2026.Specialist, Badge2026.WhatsTheOtherPadFor, KindOfYear2026.TheGrudgeMatch),
            (chosen.Type, chosen.BehindTheType, chosen.Year));

        var before = chosen with { Type = PlayerType2026.Collector, Year = KindOfYear2026.TheMarathon };
        Assert.Equal(before, await SummaryAfterARelease(before));
        Assert.Equal(chosen, await SummaryAfterARelease(before with { Rules = chosen.Rules - 1 }));
        Assert.Equal(chosen, await SummaryAfterARelease(before with
            { BehindTheType = Badge2026.MainDancer, Year = KindOfYear2026.TheComeback }));
    }

    private async Task<RecapSummary> SummaryAfterARelease(RecapSummary before)
    {
        var (at, recap) = _saved[PlayerOne];
        _saved[PlayerOne] = (at, recap with { Summary = before });
        TheSiteStartsWithNewSlides();
        await WorkEverybodyOut();
        var after = _saved[PlayerOne].Recap.Summary;
        return after with { Badges = before.Badges, Achievements = before.Achievements };
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public async Task ASecondAccountGetsARecapOfItsOwnAndIsCountedInNobodyElses()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 10; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).Judged().At(Played.AddDays(7).AddMinutes(4 * i)));
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));

        await WorkEverybodyOut();

        Assert.True(_saved[second].Recap.Summary.IsSecondAccount);
        Assert.False(_saved[PlayerOne].Recap.Summary.IsSecondAccount);
        Assert.Equal(1, Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf!.People);
        Assert.Equal(2, _shared!.Players);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    [Trait("Verifies", "DECK-010")]
    public async Task WhoHoldsABadgeIsSavedAndCountedAndASecondAccountIsNot()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 50; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).At(Played.AddDays(7).AddMinutes(4 * i)));

        await WorkEverybodyOut();

        Assert.Contains(Badge2026.WhatsTheOtherPadFor, _saved[PlayerOne].Recap.Summary.Badges);
        Assert.Contains(Badge2026.WhatsTheOtherPadFor, _saved[second].Recap.Summary.Badges);
        Assert.DoesNotContain(Badge2026.JoinedAtTheBar, _saved[second].Recap.Summary.Badges);
        Assert.Empty(_saved[PlayerTwo].Recap.Summary.Badges);
        Assert.Equal(1, _shared!.BadgeHolders[Badge2026.WhatsTheOtherPadFor]);
        Assert.Equal(0, _shared.BadgeHolders[Badge2026.IPaidForTheWholeStage]);
    }

    [Theory]
    [Trait("Verifies", "Y26-023")]
    [InlineData(0, true)]
    [InlineData(9, false)]
    public async Task WhoeverHasPlayedPhoenix2EnoughHasTheirRatingsOnPhoenixReadForAPlayThereWithoutADateAlone(int hoursOfTheSitesClock, bool areRead)
    {
        _plays.AddRange(Enumerable.Range(0, 50).Select(i => new PlayBuilder().By(PlayerOne).On(_chart.Id).At(Played.AddMinutes(4 * i)).Build()));
        _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(_chart.Id).At(Played.ToOffset(TimeSpan.FromHours(hoursOfTheSitesClock))));

        await Reader().Read(RecapEditions.Year2026, [PlayerOne], CancellationToken.None);

        _ratingHistory.Verify(r => r.GetHistory(MixEnum.Phoenix, It.Is<IEnumerable<Guid>>(ids => ids.Contains(PlayerOne)), It.IsAny<CancellationToken>()),
            Times.Exactly(areRead ? 1 : 0));
    }

    [Theory]
    [Trait("Verifies", "Y26TYPE-017")]
    [InlineData("2027-01-09", "2027-01-09", "2027-01-30")]
    [InlineData("2026-10-20", "2026-10-20", "2026-12-01")]
    [InlineData("2026-10-02", "2026-09-01", "2026-10-02")]
    public async Task AYearGoesByTheFirstRatingFromItsLastPlayOnAlsoOneOfJanuaryAndElseByTheLastInIt(string goesBy, string first, string second)
    {
        _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(_chart.Id).At(Played));
        var reader = Reader();
        PlayerRatingRecord ARating(string day, int passes) => new(PlayerOne, DateTimeOffset.Parse($"{day}T18:00:00Z"), 17, 9, 9, 9, passes);
        _ratingHistory.Setup(r => r.GetHistory(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([ARating(second, 440), ARating(first, 427), ARating("2025-12-20", 412)]);

        var ratings = Assert.Single((await reader.Read(RecapEditions.Year2026, [PlayerOne], CancellationToken.None)).Players).PhoenixRatings;

        Assert.Equal((DateOnly.Parse(goesBy), goesBy == first ? 15 : 28), (ratings.LastInIt!.Day, ratings.PassesGained));
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public async Task ThePassCountsOfTheLastRatingBeforeTheYearAndOfTheLastInItAreRead()
    {
        _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(_chart.Id).At(Played));
        PlayerRatingRecord ARating(DateTimeOffset at, double level, int passes) => new(PlayerOne, at, level, 9, 9, 9, passes);
        var reader = Reader();
        _ratingHistory.Setup(r => r.GetHistory(MixEnum.Phoenix, It.Is<IEnumerable<Guid>>(ids => ids.Contains(PlayerOne)),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            ARating(RecapEditions.Year2026.From.AddDays(30), 17.5, 120), ARating(RecapEditions.Year2026.From.AddHours(-1), 17, 100),
            ARating(RecapEditions.Year2026.From.AddDays(-90), 16, 40), ARating(RecapEditions.Year2026.Until.AddHours(-1), 18, 131),
            ARating(RecapEditions.Year2026.Until, 19, 400)
        });

        var read = await reader.Read(RecapEditions.Year2026, [PlayerOne], CancellationToken.None);

        var ratings = Assert.Single(read.Players).PhoenixRatings;
        Assert.Equal(new RatedOnPhoenix(new Rated(new DateOnly(2026, 1, 1), 17, 100), new Rated(new DateOnly(2027, 1, 1), 18, 131)), ratings);
        Assert.Equal(31, ratings.PassesGained);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-001")]
    [Trait("Verifies", "DECK-010")]
    public async Task WhoHoldsAnAchievementIsSavedWithWhatTheyDidAndCountedAndASecondAccountIsNot()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 11; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).Scoring(i < 10 ? 950_000 : 1_000_000).Judged()
                    .At(Played.AddDays(7).AddMinutes(4 * i)));

        await WorkEverybodyOut();

        var million = new Achieved(_chart.Id, null, null, null);
        Assert.Equal(million, _saved[PlayerOne].Recap.Summary.Achievements[Achievement2026.ACoolMillion]);
        Assert.Equal(million, _saved[second].Recap.Summary.Achievements[Achievement2026.ACoolMillion]);
        Assert.DoesNotContain(Achievement2026.PerfectCouple, _saved[PlayerOne].Recap.Summary.Achievements.Keys);
        Assert.Empty(_saved[PlayerTwo].Recap.Summary.Achievements);
        Assert.Equal(1, _shared!.AchievementHolders[Achievement2026.ACoolMillion]);
        Assert.Equal(0, _shared.AchievementHolders[Achievement2026.TacoCat]);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    [Trait("Verifies", "Y26FEAT-008")]
    public async Task TitlesAndTheChartsPiuCenterCallsBracketsAreReadForThem()
    {
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).ToArray();
        _titlesHeld.AddRange(titles.Take(68).Select(title => new TitleAchievedRecord(PlayerOne, title, ParagonLevel.None)));
        _brackets = .75m;
        _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).Scoring(995_400).At(Played.AddDays(1)));

        await WorkEverybodyOut();

        var achieved = _saved[PlayerOne].Recap.Summary.Achievements;
        Assert.Equal(new Achieved(null, 68, 272, null), achieved[Achievement2026.TitleHunter]);
        Assert.Equal(new Achieved(_chart.Id, null, null, 995_400), achieved[Achievement2026.BigFeetOrInjuredBack]);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(28, true)]
    [InlineData(27, false)]
    public async Task ADayAloneIsSettledFourWeeksLater(int daysAgo, bool isHeld)
    {
        var alone = DateOnly.FromDateTime(December.UtcDateTime).AddDays(-daysAgo);
        var others = Guid.NewGuid();
        foreach (var userId in new[] { PlayerOne, PlayerTwo, others }) _countries[userId] = "Peru";
        _plays.Clear();
        for (var day = -9; day <= 9; day++)
            _plays.Add(new PlayBuilder().By(day == 0 ? PlayerOne : PlayerTwo).On(_chart)
                .At(new DateTimeOffset(alone.AddDays(day), new TimeOnly(19, 0), TimeSpan.Zero).ToOffset(TimeSpan.FromHours(9))));
        _plays.Add(new PlayBuilder().By(others).On(_chart).At(Played));

        await WorkEverybodyOut();

        Assert.Equal(isHeld, _saved[PlayerOne].Recap.Summary.Achievements.ContainsKey(Achievement2026.NotOnMyWatch));
    }
}
