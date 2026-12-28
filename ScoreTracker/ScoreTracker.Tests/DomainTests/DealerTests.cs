using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class DealerTests
{
    private const int Draws = 10_000;
    private const double TwoPoints = 0.02;

    private readonly Dealer _dealer = new(new Dice(20261228));

    private static readonly IReadOnlyList<Chart> S18ToS22 = Folder("S", 18, 22, 12);
    private static readonly IReadOnlyList<Chart> D20ToD22 = Folder("D", 20, 22, 12);

    [Fact]
    [Trait("Verifies", "DRAWPLAN-002")]
    public void EveryChartIsAsLikelyAsAnyOther()
    {
        var charts = S18ToS22.Take(8).ToArray();

        var came = Enumerable.Range(0, Draws)
            .SelectMany(_ => Deal(Empty(DrawPlan.From([Bucket(1, 2)])), Pile(1, 2, charts)).Cards)
            .CountBy(card => card.ChartId).ToDictionary();

        Assert.All(charts, chart => AssertFair(2.0 / 8, (double)came[chart.Id] / Draws));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-003")]
    public void OneEachDealsOneCardFromEveryLevel()
    {
        var pile = Pile(1, 5, S18ToS22, oneEach: true);

        Assert.Equal([18, 19, 20, 21, 22], LevelsOf(Deal(Empty(DrawPlan.From([pile.Bucket])), pile), pile).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-003")]
    public void ALevelWithNoChartLeftGivesNoCardAndNoOtherASecondOne()
    {
        var charts = S18ToS22.Where(chart => chart.Level != 20).ToArray();
        var pile = Pile(1, 5, charts, oneEach: true, levels: S18ToS22.Select(LevelOf).Distinct().ToArray());

        Assert.Equal([18, 19, 21, 22], LevelsOf(Deal(Empty(DrawPlan.From([pile.Bucket])), pile), pile).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-004")]
    public void OddsAreTheLevelsHoweverManyChartsItHas()
    {
        var charts = Folder("S", 20, 20, 40).Concat(Folder("S", 21, 21, 10)).ToArray();
        var pile = Pile(1, 1, charts, odds: new Dictionary<FilterLevel, int> { [Level("S20")] = 1, [Level("S21")] = 3 });

        var ofS21 = Enumerable.Range(0, Draws)
            .Count(_ => LevelsOf(Deal(Empty(DrawPlan.From([pile.Bucket])), pile), pile).Single() == 21);

        AssertFair(0.75, (double)ofS21 / Draws);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-004")]
    public void OddsGoByTheLevelsThatStillHaveAChart()
    {
        var charts = Folder("S", 20, 20, 5).Concat(Folder("S", 21, 21, 1)).ToArray();
        var pile = Pile(1, 6, charts, odds: new Dictionary<FilterLevel, int> { [Level("S20")] = 1, [Level("S21")] = 99 });

        Assert.Equal([20, 20, 20, 20, 20, 21], LevelsOf(Deal(Empty(DrawPlan.From([pile.Bucket])), pile), pile).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-005")]
    public void ASongComesOnceAsLongAsThereAreOthers()
    {
        var (goodNight, itsOther, paradoxx) = (AChart("Good Night", "S20"), AChart("Good Night", "S22"), AChart("Paradoxx", "S21"));
        Chart[] charts = [goodNight, itsOther, paradoxx];

        for (var i = 0; i < 50; i++)
        {
            var two = Deal(Empty(DrawPlan.From([Bucket(1, 2)])), Pile(1, 2, charts)).Cards;
            Assert.Equal(2, two.Count);
            Assert.Contains(two, card => card.ChartId == paradoxx.Id);
        }

        Assert.Equal(charts.Select(chart => chart.Id).Order(),
            Deal(Empty(DrawPlan.From([Bucket(1, 3)])), Pile(1, 3, charts)).Cards.Select(card => card.ChartId).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-005")]
    public void WhatLayThereComesBackOnlyWhenNothingNewIsLeft()
    {
        var charts = S18ToS22.Take(5).ToArray();
        var pile = Pile(1, 3, charts);
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket])), pile);

        var again = Deal(draw, pile);

        Assert.Equal(3, again.Cards.Select(card => card.ChartId).Distinct().Count());
        Assert.Single(again.Cards.Select(card => card.ChartId).Intersect(draw.Cards.Select(card => card.ChartId)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-005")]
    public void OneChartIsNeverInTwoBuckets()
    {
        var charts = S18ToS22.Take(7).ToArray();

        var draw = Deal(Empty(DrawPlan.From([Bucket(1, 3), Bucket(2, 3)])), Pile(1, 3, charts), Pile(2, 3, charts));

        Assert.Equal(6, draw.Cards.Select(card => card.ChartId).Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-006")]
    public void TheSameChartCanComeTwice()
    {
        var pile = Pile(1, 5, S18ToS22.Take(2).ToArray());

        var draw = Deal(Empty(DrawPlan.From([pile.Bucket], oneChartPerSong: false, chartsCanComeTwice: true)), pile);

        Assert.Equal(5, draw.Cards.Count);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-007")]
    public void TheBucketWithTheFewestChartsIsDealtFirst()
    {
        var narrow = S18ToS22.Take(2).ToArray();
        var plan = DrawPlan.From([Bucket(1, 5), Bucket(2, 2)]);

        for (var i = 0; i < 50; i++)
        {
            var draw = Deal(Empty(plan), Pile(1, 5, S18ToS22.Take(52).ToArray()), Pile(2, 2, narrow));
            Assert.Equal(7, draw.Cards.Count);
            Assert.Equal(narrow.Select(chart => chart.Id).Order(),
                draw.Cards.Where(card => card.Bucket == 2).Select(card => card.ChartId).Order());
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-007")]
    public void ABucketWithFewerChartsThanCardsGetsNoneFromAnother()
    {
        var draw = Deal(Empty(DrawPlan.From([Bucket(1, 4), Bucket(2, 2)])), Pile(1, 4, D20ToD22.Take(2).ToArray()),
            Pile(2, 2, S18ToS22));

        Assert.Equal([(1, 2), (2, 2)], draw.Cards.CountBy(card => card.Bucket!.Value).Select(kv => (kv.Key, kv.Value)).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-008")]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void NoPlaceInTheLineIsMoreABucketsThanAnother()
    {
        var plan = DrawPlan.From([Bucket(1, 2), Bucket(2, 4)]);
        Pile[] piles = [Pile(1, 2, D20ToD22), Pile(2, 4, S18ToS22)];

        AssertEveryPlaceIsFair(2, 6, () => Deal(Empty(plan), piles));
        AssertEveryPlaceIsFair(2, 6, () => Deal(Deal(Empty(plan), piles), piles));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-008")]
    [Trait("Verifies", "DRAWPLAN-010")]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void NorWhenTheBucketCameLaterOrWasDrawnAgainAlone()
    {
        var (singles, doubles) = (Pile(2, 4, S18ToS22), Pile(1, 2, D20ToD22));

        AssertEveryPlaceIsFair(2, 6, () => WithABucketThatCameLater(singles));
        AssertEveryPlaceIsFair(2, 6, () =>
        {
            var draw = WithABucketThatCameLater(singles);
            return _dealer.Deal(Table(draw, [doubles, singles], draw.Cards.Where(card => card.Bucket == 1)));
        });
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-008")]
    public void EasiestFirstIsByLevelACoOpByItsScoringLevelAndOneWithoutBeforeAllOthers()
    {
        var (s22, s18, d20) = (AChart("Murdoch", "S22"), AChart("Paradoxx", "S18"), AChart("Odin", "D20"));
        var (measured, unknown) = (AChart("Nyarlathotep", "CoOp2"), AChart("Super Stylin", "CoOp5"));
        var scoringLevels = new Dictionary<Guid, double> { [measured.Id] = 19.4 };
        Chart[] charts = [s22, s18, d20, measured, unknown];

        Assert.Equal([unknown.Id, s18.Id, measured.Id, d20.Id, s22.Id], Line(DrawOrder.EasiestFirst));
        Assert.Equal([s22.Id, d20.Id, measured.Id, s18.Id, unknown.Id], Line(DrawOrder.HardestFirst));
        return;

        IEnumerable<Guid> Line(DrawOrder order)
        {
            var draw = Empty(DrawPlan.From([Bucket(1, 5)], order));
            return _dealer.Deal(Table(draw, [Pile(1, 5, charts)], [], scoringLevels)).Cards.Select(card => card.ChartId);
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-008")]
    public void CardsOfOneLevelComeInRandomOrder()
    {
        var plan = DrawPlan.From([Bucket(1, 1), Bucket(2, 1)], DrawOrder.EasiestFirst);
        Pile[] piles = [Pile(1, 1, Folder("S", 20, 20, 5)), Pile(2, 1, Folder("D", 20, 20, 5))];

        AssertEveryPlaceIsFair(1, 2, () => Deal(Empty(plan), piles));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void AKeptCardStaysWhereItLiesAndCountsTowardItsBucket()
    {
        var pile = Pile(1, 3, S18ToS22);
        var draw = Keep(Deal(Empty(DrawPlan.From([pile.Bucket])), pile), 0);

        var again = Deal(draw, pile);

        Assert.Equal(3, again.Cards.Count);
        Assert.Equal(draw.Cards[0], again.Cards[0]);
        Assert.Empty(again.Cards.Skip(1).Select(card => card.ChartId).Intersect(draw.Cards.Select(card => card.ChartId)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    public void APickedChartStaysWhereItLiesOnTopOfAllNumbersAlsoInOrder()
    {
        var pile = Pile(1, 3, S18ToS22);
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket], DrawOrder.EasiestFirst)), pile);
        var picked = new OpenCard(Guid.NewGuid(), D20ToD22[^1].Id);
        draw = draw with { Cards = [picked, ..draw.Cards] };

        var again = Deal(draw, pile);

        Assert.Equal(4, again.Cards.Count);
        Assert.Equal(picked, again.Cards[0]);
        Assert.Equal(LevelsOf(again, pile).Order(), LevelsOf(again, pile));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    public void AKeptCardIsOneMoreOnceTheFilterDoesNotFindIt()
    {
        var (before, now) = (Pile(1, 3, S18ToS22), Pile(1, 3, D20ToD22));
        var draw = Keep(Deal(Empty(DrawPlan.From([before.Bucket])), before), 1);

        var again = _dealer.Deal(Table(draw, [now], draw.Cards));

        Assert.Equal(4, again.Cards.Count);
        Assert.Contains(draw.Cards[1], again.Cards);
        Assert.Equal(3, again.Cards.Count(card => now.Has(card.ChartId)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    public void WithOneEachASecondKeptCardOfALevelIsOneMore()
    {
        var pile = Pile(1, 5, S18ToS22, oneEach: true);
        var ofS20 = S18ToS22.Where(chart => chart.Level == 20).Take(2)
            .Select(chart => new OpenCard(Guid.NewGuid(), chart.Id, pile.Bucket, true)).ToArray();

        var draw = Deal(Empty(DrawPlan.From([pile.Bucket])) with { Cards = ofS20 }, pile);

        Assert.Equal([18, 19, 20, 20, 21, 22], LevelsOf(draw, pile).Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void OnlyTheBucketThatWasChangedIsDrawnAgainAndLiesWhereItsCardsLay()
    {
        var (doubles, singles) = (Pile(1, 2, D20ToD22), Pile(2, 5, S18ToS22));
        var others = Folder("D", 21, 23, 8);
        var draw = Deal(Empty(DrawPlan.From([doubles.Bucket, singles.Bucket])), doubles, singles);

        var again = _dealer.Deal(Table(draw, [Pile(1, 2, others), singles], draw.Cards.Where(card => card.Bucket == 1)));

        Assert.Equal(draw.Cards.Select(card => card.Bucket), again.Cards.Select(card => card.Bucket));
        Assert.Equal(draw.Cards.Where(card => card.Bucket == 2), again.Cards.Where(card => card.Bucket == 2));
        Assert.All(again.Cards.Where(card => card.Bucket == 1),
            card => Assert.Contains(others, chart => chart.Id == card.ChartId));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void AHigherNumberDealsOnlyTheCardsThatAreMissing()
    {
        var draw = Deal(Empty(DrawPlan.From([Bucket(1, 3)])), Pile(1, 3, S18ToS22));

        var more = Deal(draw, Pile(1, 5, S18ToS22));

        Assert.Equal(5, more.Cards.Count);
        Assert.Equal(draw.Cards, more.Cards.Where(draw.Cards.Contains));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void OneEachTurnedOnTakesEverySecondCardOfALevelAndDealsWhatIsMissing()
    {
        var s18 = S18ToS22.Where(chart => chart.Level == 18).ToArray();
        var s19 = S18ToS22.First(chart => chart.Level == 19);
        var bucket = Bucket(1, 3);
        OpenCard[] lay = [ACard(s18[0], bucket), ACard(s18[1], bucket), ACard(s19, bucket)];
        var pile = Pile(1, 5, S18ToS22, oneEach: true);

        var draw = Deal(Empty(DrawPlan.From([bucket])) with { Cards = lay }, pile);

        Assert.Equal([18, 19, 20, 21, 22], LevelsOf(draw, pile).Order());
        Assert.Equal([lay[0], lay[2]], draw.Cards.Where(lay.Contains));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public void ACardThatLiesFaceDownIsDealtWhereItLies()
    {
        var draw = Deal(Empty(DrawPlan.From([Bucket(1, 3)])), Pile(1, 3, S18ToS22));
        var table = Table(draw, [Pile(1, 5, S18ToS22)], []);

        var faceDown = _dealer.FaceDown(table, table.Look());
        var still = _dealer.FaceDown(Table(draw with { FaceDown = faceDown }, [Pile(1, 5, S18ToS22)], []), table.Look());
        var dealt = _dealer.Deal(Table(draw with { FaceDown = faceDown }, [Pile(1, 5, S18ToS22)], []));

        Assert.Equal(2, faceDown.Count);
        Assert.Equal(faceDown, still);
        Assert.Equal(faceDown.Select(card => card.Place),
            dealt.Cards.Select((card, i) => (card, i)).Where(one => !draw.Cards.Contains(one.card)).Select(one => one.i));
        Assert.Empty(dealt.FaceDown);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void OneMoreIsTheLastInTheLineWhateverTheOrder()
    {
        var pile = Pile(1, 3, S18ToS22.Where(chart => chart.Level > 20).ToArray());
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket], DrawOrder.EasiestFirst)), pile);
        var withS20s = Pile(1, 3, S18ToS22.Where(chart => chart.Level == 20).ToArray());

        var more = _dealer.DealOne(Table(draw, [withS20s], []), 1, null, null)!;

        Assert.Equal(draw.Cards, more.Draw.Cards.Take(3));
        Assert.Equal(more.Card, more.Draw.Cards[3]);
        Assert.Equal(4, more.Draw.Plan.Buckets[0].Cards);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void OneMoreTurnsOneEachOffAndThirtyIsTheMost()
    {
        var pile = Pile(1, 5, S18ToS22, oneEach: true);
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket])), pile);
        var full = Pile(1, 30, S18ToS22);

        var more = _dealer.DealOne(Table(draw, [pile], []), 1, null, null)!.Draw.Plan.Buckets[0];

        Assert.Equal((6, false), (more.Cards, more.OneEach));
        Assert.Null(_dealer.DealOne(Table(Deal(Empty(DrawPlan.From([full.Bucket])), full), [full], []), 1, null, null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void ASwapBringsAnotherChartInItsPlace(bool chartsCanComeTwice)
    {
        var pile = Pile(1, 3, S18ToS22.Take(4).ToArray());
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket], oneChartPerSong: false, chartsCanComeTwice: chartsCanComeTwice)),
            pile);

        for (var i = 0; i < 50; i++)
        {
            var swapped = _dealer.DealOne(Table(draw, [pile], []), 1, null, draw.Cards[1].Id)!;
            Assert.NotEqual(draw.Cards[1].ChartId, swapped.Card.ChartId);
            Assert.Equal([draw.Cards[0], swapped.Card, draw.Cards[2]], swapped.Draw.Cards);
            Assert.Equal(3, swapped.Draw.Plan.Buckets[0].Cards);
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void WithOneEachASwapBringsOneOfTheSameLevel()
    {
        var pile = Pile(1, 5, S18ToS22, oneEach: true);
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket])), pile);

        foreach (var card in draw.Cards)
        {
            var swapped = _dealer.DealOne(Table(draw, [pile], []), 1, null, card.Id)!;
            Assert.Equal(LevelsOf(draw, pile), LevelsOf(swapped.Draw, pile));
            Assert.True(swapped.Draw.Plan.Buckets[0].OneEach);
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void ASwapWithNoOtherChartLeftBringsNothing()
    {
        var pile = Pile(1, 3, S18ToS22.Take(3).ToArray());
        var draw = Deal(Empty(DrawPlan.From([pile.Bucket])), pile);

        Assert.Null(_dealer.DealOne(Table(draw, [pile], []), 1, null, draw.Cards[0].Id));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void ASwapOfACardThatWasOneMoreLeavesTheOthersLying()
    {
        var pile = Pile(1, 2, D20ToD22);
        var kept = ACard(S18ToS22[0], Bucket(1, 2)) with { IsKept = true };
        var draw = _dealer.Deal(Table(Empty(DrawPlan.From([pile.Bucket])) with { Cards = [kept] }, [pile], [kept]));

        var swapped = _dealer.DealOne(Table(draw, [pile], [kept]), 1, null, kept.Id)!.Draw;

        var survey = Table(swapped, [Pile(1, swapped.Plan.Buckets[0].Cards, D20ToD22)], []).Look();
        Assert.Equal(3, swapped.Cards.Count);
        Assert.Empty(survey.Parts[0].Back);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public void ACardThatIsTurnedOverIsDealtInItsPlaceAndTheOtherStaysFaceDown()
    {
        var draw = Deal(Empty(DrawPlan.From([Bucket(1, 3)])), Pile(1, 3, S18ToS22)) with
        {
            FaceDown = [new FaceDownCard(1, 1), new FaceDownCard(1, 3)]
        };
        var pile = Pile(1, 5, S18ToS22);

        var turned = _dealer.DealOne(Table(draw, [pile], []), 1, 3, null)!;

        Assert.Equal([draw.Cards[0], draw.Cards[1], turned.Card, draw.Cards[2]], turned.Draw.Cards);
        Assert.Equal([new FaceDownCard(1, 1)], turned.Draw.FaceDown);
        Assert.Equal(5, turned.Draw.Plan.Buckets[0].Cards);
    }

    private OpenDraw WithABucketThatCameLater(Pile singles)
    {
        var draw = Deal(Empty(DrawPlan.From([singles.Bucket])), singles);
        var one = Pile(1, 1, D20ToD22);
        draw = draw with { Plan = draw.Plan.With(one.Bucket) };
        draw = _dealer.DealOne(Table(draw, [singles, one], []), 1, null, null)!.Draw;
        return Deal(draw, singles, Pile(1, 2, D20ToD22));
    }

    private static void AssertEveryPlaceIsFair(int cards, int places, Func<OpenDraw> deal)
    {
        var held = new int[places];
        for (var i = 0; i < Draws; i++)
        {
            var line = deal().Cards;
            Assert.Equal(places, line.Count);
            for (var place = 0; place < places; place++)
                if (line[place].Bucket == 1)
                    held[place]++;
        }

        Assert.All(held, times => AssertFair((double)cards / places, (double)times / Draws));
    }

    private static void AssertFair(double share, double was)
    {
        Assert.InRange(was, share - TwoPoints, share + TwoPoints);
    }

    private OpenDraw Deal(OpenDraw draw, params Pile[] piles)
    {
        return _dealer.Deal(Table(draw, piles, []));
    }

    private static DrawTable Table(OpenDraw draw, IReadOnlyList<Pile> piles, IEnumerable<OpenCard> fromSomethingElse,
        Dictionary<Guid, double>? scoringLevels = null)
    {
        var charts = piles.SelectMany(pile => pile.Charts).Concat(S18ToS22).Concat(D20ToD22)
            .DistinctBy(chart => chart.Id).ToDictionary(chart => chart.Id);
        return new DrawTable(draw, charts, piles, fromSomethingElse.Select(card => card.Id).ToHashSet(),
            scoringLevels ?? new Dictionary<Guid, double>());
    }

    private static OpenDraw Empty(DrawPlan plan)
    {
        return new OpenDraw(MixEnum.Phoenix2, plan, []);
    }

    private static OpenDraw Keep(OpenDraw draw, int place)
    {
        return draw with { Cards = draw.Cards.Select((card, i) => i == place ? card with { IsKept = true } : card).ToArray() };
    }

    private static OpenCard ACard(Chart chart, DrawBucket bucket)
    {
        return new OpenCard(Guid.NewGuid(), chart.Id, bucket);
    }

    private static DrawBucket Bucket(int number, int cards)
    {
        return DrawBucket.From(number, cards, "");
    }

    private static Pile Pile(int number, int cards, IReadOnlyList<Chart> charts, bool oneEach = false,
        IReadOnlyDictionary<FilterLevel, int>? odds = null, IReadOnlyList<FilterLevel>? levels = null)
    {
        return new Pile(DrawBucket.From(number, cards, "", oneEach, odds), charts,
            levels ?? charts.Select(LevelOf).Distinct().ToArray());
    }

    private static FilterLevel LevelOf(Chart chart)
    {
        return Randomizer.Domain.Pile.LevelOf(chart);
    }

    private static FilterLevel Level(string level)
    {
        return LevelOf(AChart("Any", level));
    }

    private static IEnumerable<int> LevelsOf(OpenDraw draw, Pile pile)
    {
        return draw.Cards.Select(card => pile.Charts.FirstOrDefault(chart => chart.Id == card.ChartId)).OfType<Chart>()
            .Select(chart => (int)chart.Level);
    }

    private static Chart AChart(string song, string level)
    {
        var letters = new string(level.TakeWhile(char.IsLetter).ToArray());
        return new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName(song)
            .WithType(ChartTypeHelperMethods.ParseChartTypeShortHand(letters)).WithLevel(int.Parse(level[letters.Length..]))
            .Build();
    }

    private static IReadOnlyList<Chart> Folder(string side, int from, int to, int charts)
    {
        return Enumerable.Range(from, to - from + 1).SelectMany(level =>
            Enumerable.Range(1, charts).Select(i => AChart($"Song {side}{level} {i}", $"{side}{level}"))).ToArray();
    }
}
