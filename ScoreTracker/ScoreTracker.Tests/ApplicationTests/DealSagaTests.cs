using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Application;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DealSagaTests
{
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IChartScoringLevelRepository> _scoringLevels = new();
    private readonly AMixToFilter _mix = new();
    private readonly DealSaga _saga;

    public DealSagaTests()
    {
        foreach (var level in Enumerable.Range(18, 6))
        foreach (var i in Enumerable.Range(1, 6))
            _mix.With($"Single {level} {i} S{level}", $"Double {level} {i} D{level}");
        _mix.Answers(_mediator);
        SignIn();
        _saga = new DealSaga(_mediator.Object, _currentUser.Object, new Dice(5), _scoringLevels.Object);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    [Trait("Verifies", "DRAWPLAN-002")]
    public async Task ABracketsDrawComesFromBothOfItsBuckets()
    {
        var draw = await Deal(Plan((2, "level between D20-D22"), (4, "level between S18-S22")));

        Assert.Equal(6, draw.Cards.Count);
        Assert.All(draw.Cards.Where(card => card.Bucket == 1), card => Assert.StartsWith("Double 2", _mix.NameOf(card.ChartId)));
        Assert.Equal(4, draw.Cards.Count(card => card.Bucket == 2 && _mix.NameOf(card.ChartId).StartsWith("Single")));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-002")]
    public async Task AFilterAboutScoresAsksAboutWhoeverDraws()
    {
        var (playerOne, playerTwo) = (Guid.NewGuid(), Guid.NewGuid());
        new AMixToFilter().With("Good Night S26", best: AMixToFilter.Pass()).Answers(_mediator, playerOne);
        new AMixToFilter().With("Good Night S26").Answers(_mediator, playerTwo);
        var plan = Plan((1, "level = S26 and passed = false"));

        SignIn(playerOne);
        Assert.Empty((await Deal(plan)).Cards);

        SignIn(playerTwo);
        Assert.Single((await Deal(plan)).Cards);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-002")]
    public async Task AFilterThatCannotBeReadDealsNothingAtAll()
    {
        var draw = await Deal(Plan((2, "level = S20"), (2, "level = S21")));
        var changed = draw with { Plan = Plan((2, "level = S20 and songType = 'Remixx'"), (3, "level = S21")) };

        Assert.Equal(changed, await _saga.Handle(new DealDrawQuery(changed), default));
        Assert.Null(await _saga.Handle(new DealCardQuery(changed, 2), default));

        var next = await Next(changed);
        Assert.Equal(0, next.Comes);
        Assert.Equal((FilterMistakeKind.NoSuchValue, null), (next.Buckets[0].Mistake?.Kind, next.Buckets[1].Mistake));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-002")]
    public async Task SignedOutAFilterAboutThePlayerDealsNothing()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        Assert.Empty((await Deal(Plan((2, "level = S20 and passed = false")))).Cards);
        Assert.Equal(2, (await Deal(Plan((2, "level = S20")))).Cards.Count);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-003")]
    public async Task OneEachGoesByTheLevelsTheFilterNames()
    {
        var draw = await Deal(DrawPlan.From([DrawBucket.From(1, 9, "level in (S20-S21, D20)", true)]));

        Assert.Equal(["D20", "S20", "S21"], draw.Cards.Select(LevelOf).Order());
        Assert.Equal((3, true), (draw.Plan.Buckets[0].Cards, draw.Plan.Buckets[0].OneEach));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public async Task TheSameFilterInAnotherOrderIsNoChange()
    {
        var draw = await Deal(Plan((3, "level between S20-S22 and passed = false and songType in ('Arcade', 'Remix')")));

        var turned = draw with { Plan = Plan((3, "songType in ('Remix', 'Arcade') and level in (S22, S20, S21) and passed = false")) };
        Assert.Empty((await Next(turned)).Buckets[0].StepsBack);

        var other = draw with { Plan = Plan((3, "level between S20-S22 and passed = false")) };
        Assert.Equal(draw.Cards.Select(card => card.Id), (await Next(other)).Buckets[0].StepsBack);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    [Trait("Verifies", "DRAWPLAN-010")]
    public async Task ACardWhoseChartWasPassedMeanwhileDoesNotStepBack()
    {
        var draw = await Deal(Plan((3, "level between S20-S22 and passed = false")));
        draw = draw with { Cards = [draw.Cards[0] with { IsKept = true }, ..draw.Cards.Skip(1)] };
        foreach (var card in draw.Cards) _mix.PassedMeanwhile(_mix.NameOf(card.ChartId));

        var next = await Next(draw);

        Assert.True(next.IsTheWholeDraw);
        Assert.Equal((0, 0), (next.Buckets[0].StepsBack.Count, next.FaceDown.Count));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    public async Task ADrawThatIsOpenedAgainHasItsKeptCardOnTopAndNoneThatStepsBack()
    {
        var draw = await Deal(Plan((3, "level = S20")));
        draw = draw with { Cards = [draw.Cards[0] with { IsKept = true }, ..draw.Cards.Skip(1)] };
        draw = await Deal(draw with { Plan = Plan((3, "level = S21")) });
        var kept = new DrawDto(Guid.NewGuid(), Guid.NewGuid(), draw.Mix, null, draw.Cards.Select((card, i) =>
            new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)).ToArray(), Plan: draw.Plan);

        var next = (await Next(OpenDraw.From(kept))).Buckets[0];

        Assert.Equal(4, kept.Cards.Count);
        Assert.Equal((0, 0), (next.StepsBack.Count, next.Missing));
        Assert.Equal([draw.Cards.Single(card => card.IsKept).Id], next.OnTop);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public async Task OtherOddsDrawTheBucketAgain()
    {
        var plan = DrawPlan.From([
            DrawBucket.From(1, 3, "level between S20-S21", odds: Odds(1, 3)), DrawBucket.From(2, 2, "level = D20")
        ]);
        var draw = await Deal(plan);

        var same = draw with { Plan = plan.With(DrawBucket.From(1, 3, "level between S20-S21", odds: Odds(2, 6))) };
        var other = draw with { Plan = plan.With(DrawBucket.From(1, 3, "level between S20-S21", odds: Odds(1, 1))) };

        Assert.True((await Next(same)).IsTheWholeDraw);
        Assert.Equal([(1, 3), (2, 0)], (await Next(other)).Buckets.Select(bucket => (bucket.Bucket, bucket.Comes)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public async Task WhatDrawWouldDealIsWhatItDeals()
    {
        var draw = await Deal(Plan((2, "level between D20-D22"), (5, "level between S18-S22")));
        Assert.Equal((7, true), (await Next(draw)) is var whole ? (whole.Comes, whole.IsTheWholeDraw) : default);

        var changed = draw with { Plan = Plan((2, "level between D21-D23"), (6, "level between S18-S22")) };
        var next = await Next(changed);
        var after = await Deal(changed with { FaceDown = next.FaceDown });

        Assert.Equal([(1, 2, 2), (2, 1, 0)], next.Buckets.Select(one => (one.Bucket, one.Comes, one.StepsBack.Count)));
        Assert.Equal(3, after.Cards.Count(card => !draw.Cards.Contains(card)));
        Assert.Equal(Assert.Single(next.FaceDown).Place,
            after.Cards.ToList().FindIndex(card => card.Bucket == 2 && !draw.Cards.Contains(card)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-007")]
    public async Task WhenNoChartFitsItSaysWhichConditionToDrop()
    {
        var mix = new AMixToFilter().With("Good Night D20", skills: ["Twists"]).With("Odin D21", skills: ["Twists"])
            .With("Paradoxx D22", skills: ["Twists"]).With("Chimera D22", chart => chart.WithAddedIn("1.03.0"))
            .With("Gargoyle D20", chart => chart.WithAddedIn("1.03.0"));
        mix.Answers(_mediator);

        var bucket = (await Next(new OpenDraw(MixEnum.Phoenix2,
            Plan((2, "level between D20-D22 and skill = 'Twists' and version = '1.03.0'")), []))).Buckets[0];

        Assert.Equal((0, 0, 2, true, null), (bucket.Charts, bucket.Comes, bucket.Missing, bucket.OneIsEnough, bucket.CardsThatWouldDo));
        Assert.Equal([
            (HelpfulChangeKind.WithoutACondition, "level between D20-D22 and version = '1.03.0'", 2, "skill = 'Twists'"),
            (HelpfulChangeKind.WithoutACondition, "level between D20-D22 and skill = 'Twists'", 3, "version = '1.03.0'")
        ], bucket.WouldHelp.Select(way => (way.Kind, way.Filter, way.Charts, way.Condition!.Text)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-007")]
    public async Task WhereNoChangeIsEnoughItSaysWhatGetsCloser()
    {
        _mix.With("One Of Two S25", "Two Of Two S26");

        var bucket = (await Next(new OpenDraw(MixEnum.Phoenix2, Plan((9, "level = S25")), []))).Buckets[0];

        Assert.Equal((1, 1, 8, false, (int?)1),
            (bucket.Charts, bucket.Comes, bucket.Missing, bucket.OneIsEnough, bucket.CardsThatWouldDo));
        var way = Assert.Single(bucket.WouldHelp);
        Assert.Equal((HelpfulChangeKind.WithMoreLevels, "level >= S23", 8), (way.Kind, way.Filter, way.Charts));
        Assert.Equal([23, 25, 26], way.Levels.Select(level => level.Number));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-003")]
    [Trait("Verifies", "DRAWPLAN-007")]
    public async Task WithOneEachItSaysWhichLevelsHaveNoneLeft()
    {
        _mix.With("Lone S24");
        var plan = DrawPlan.From([DrawBucket.From(1, 3, "level between S22-S24 and passed = false", true)]);
        _mix.PassedMeanwhile("Lone S24");

        var bucket = (await Next(new OpenDraw(MixEnum.Phoenix2, plan, []))).Buckets[0];

        Assert.Equal((12, 2, 1), (bucket.Charts, bucket.Comes, bucket.Missing));
        Assert.Equal([24], bucket.LevelsWithNoneLeft.Select(level => level.Number));
        Assert.Equal([24], bucket.LevelsWithoutAChart.Select(level => level.Number));
        Assert.Equal([(HelpfulChangeKind.WithoutACondition, "level between S22-S24"),
                (HelpfulChangeKind.WithoutLevels, "level between S22-S23 and passed = false")],
            bucket.WouldHelp.Select(way => (way.Kind, way.Filter)));
    }

    [Fact]
    [Trait("Verifies", "RAND-023")]
    public async Task WhatWouldHelpIsWorkedOutForTheFirstThreeBucketsThatLackCharts()
    {
        var next = await Next(new OpenDraw(MixEnum.Phoenix2,
            Plan((2, "level = S20"), (9, "level = S18"), (9, "level = S22"), (9, "level = D18"), (9, "level = D22")), []));

        Assert.Equal([0, 3, 3, 3, 3], next.Buckets.Select(bucket => bucket.Missing));
        Assert.Equal([0, 1, 1, 1, 0], next.Buckets.Select(bucket => bucket.WouldHelp.Count));
        Assert.Equal(6, next.Buckets[4].CardsThatWouldDo);
    }

    [Fact]
    [Trait("Verifies", "RAND-023")]
    public async Task OfALongFilterTheFirstEightConditionsAreTried()
    {
        var conditions = string.Join(" and ", Enumerable.Range(1, 40).Select(count => $"noteCount <> {count}"));
        var plan = Plan(Enumerable.Range(1, 30).Select(_ => (2, $"level = S20 and {conditions} and debut = false")).ToArray());

        var early = await Next(new OpenDraw(MixEnum.Phoenix2, Plan((2, $"debut = false and level = S20 and {conditions}")), []));
        _mediator.Invocations.Clear();
        var late = await Next(new OpenDraw(MixEnum.Phoenix2, plan, []));

        Assert.Equal("debut = false", Assert.Single(early.Buckets[0].WouldHelp).Condition!.Text);
        Assert.All(late.Buckets, bucket => Assert.Equal((2, 0), (bucket.Missing, bucket.WouldHelp.Count)));
        Assert.InRange(_mediator.Invocations.Count, 31, 31 + 3 * 12);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-010")]
    public async Task KeptCardsFromManyFiltersAreComparedWithEightOfThem()
    {
        var draw = await Deal(Plan((12, "level = S20 or level = S21")));
        var now = DrawBucket.From(1, 12, "level in (S20, S21)");
        draw = draw with
        {
            Plan = draw.Plan.With(now), Cards = draw.Cards.Select((card, i) => card with
            {
                IsKept = true, From = DrawBucket.From(1, 12, i == 0 ? "level in (S21, S20)" : $"level in (S20, S21) and noteCount <> {i}")
            }).ToArray()
        };
        _mediator.Invocations.Clear();

        var dealt = await Deal(draw);

        Assert.Equal(draw.Cards, dealt.Cards);
        Assert.InRange(_mediator.Invocations.Count, 1, 11);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task ANewBucketsFirstCardLiesAnywhereAndItsNumberStays()
    {
        var draw = await Deal(Plan((3, "level = S20")));
        var places = new HashSet<int>();

        for (var i = 0; i < 40; i++)
        {
            var with = draw with { Plan = draw.Plan.With(DrawBucket.From(draw.Plan.NextNumber, 1, "level = S21")) };
            var dealt = await _saga.Handle(new DealCardQuery(with, 2), default);
            places.Add(dealt!.Draw.Cards.ToList().IndexOf(dealt.Card));
            Assert.Equal(1, dealt.Draw.Plan.Find(2)!.Cards);
            Assert.Equal(draw.Cards, dealt.Draw.Cards.Where(card => card != dealt.Card));
        }

        Assert.Equal([0, 1, 2, 3], places.Order());
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task ACardThatIsTakenOutTakesItsNumberAlongAndTheLastOneItsBucket()
    {
        var draw = await Deal(Plan((2, "level = S20"), (1, "level = D20")));
        var single = draw.Cards.First(card => card.Bucket == 1).Id;
        var twice = draw.Cards.First(card => card.Bucket == 2).Id;

        var without = draw.TakeOut(single, await Next(draw));
        Assert.Equal((1, 2), (without.Plan.Find(1)!.Cards, without.Cards.Count));

        without = without.TakeOut(twice, await Next(without));
        Assert.Equal([1], without.Plan.Buckets.Select(bucket => bucket.Number));

        Assert.Equal(without, without.TakeOut(without.Cards.Single().Id, await Next(without)));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task AKeptCardOnTopLeavesTheNumberAloneAndStaysAsAPickedOne()
    {
        var draw = await Deal(Plan((2, "level = S20"), (1, "level = D20")));
        var kept = draw.Cards.First(card => card.Bucket == 1);
        draw = draw with { Cards = draw.Cards.Select(card => card == kept ? card with { IsKept = true } : card).ToArray() };
        draw = await Deal(draw with { Plan = Plan((2, "level = S21"), (1, "level = D20")) });
        var next = await Next(draw);

        Assert.True(next.IsOnTop(kept.Id));
        Assert.Equal(2, draw.TakeOut(kept.Id, next).Plan.Find(1)!.Cards);

        var left = draw.WithoutBucket(1, next);
        Assert.Equal([2], left.Plan.Buckets.Select(bucket => bucket.Number));
        Assert.Equal([kept.Id], left.Cards.Where(card => card.IsPicked).Select(card => card.Id));
        Assert.Equal(2, left.Cards.Count);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task ALowerNumberTakesTheLastCardsAndAHigherOneRightAfterBringsThemBack()
    {
        var draw = await Deal(Plan((4, "level = S20"), (2, "level = D20")));
        var next = await Next(draw);
        var last = draw.Cards.Where(card => card.Bucket == 1).TakeLast(3).ToArray();

        var fewer = draw.WithNumber(1, 2, next).WithNumber(1, 1, next);
        Assert.Equal((1, 3), (fewer.Plan.Find(1)!.Cards, fewer.Cards.Count));
        Assert.Empty(fewer.Cards.Intersect(last));

        Assert.Equal(draw.Cards, fewer.WithNumber(1, 4, next).Cards);
        Assert.Equal(draw.Cards.Count - 3, fewer.Add(_mix.IdOf("Single 23 1 S23")).WithNumber(1, 4, next).Cards.Count(card => !card.IsPicked));
    }

    [Theory]
    [InlineData("Draw", 2)]
    [InlineData("One more", 3)]
    [InlineData("Swap", 2)]
    [Trait("Verifies", "DRAWPLAN-005")]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task ACardThatWentWithALowerNumberStaysAwayOnceSomethingWasDealt(string dealt, int cards)
    {
        for (var i = 0; i < 40; i++)
        {
            var draw = await Deal(Plan((3, "level = S20")));
            var went = draw.Cards[2];
            draw = draw.WithNumber(1, 2, await Next(draw));

            draw = dealt switch
            {
                "Draw" => await Deal(draw),
                "One more" => (await _saga.Handle(new DealCardQuery(draw, 1), default))!.Draw,
                _ => (await _saga.Handle(new DealCardQuery(draw, 1, InPlaceOf: draw.Cards[0].Id), default))!.Draw
            };
            draw = draw.WithNumber(1, cards + 1, await Next(draw));

            Assert.Equal(cards, draw.Cards.Count);
            Assert.DoesNotContain(draw.Cards, card => card.Id == went.Id);
            Assert.Equal(cards, draw.Cards.Select(card => card.ChartId).Distinct().Count());
            Assert.Equal(1, Assert.Single((await Next(draw)).FaceDown).Bucket);
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-009")]
    [Trait("Verifies", "DRAWPLAN-011")]
    public async Task AChartAddedByNameIsPickedTheLastInTheLineAndThereOnce()
    {
        var draw = await Deal(Plan((3, "level = S20")));

        var with = draw.Add(_mix.IdOf("Double 22 1 D22"));

        Assert.Equal((4, 3, true), (with.Cards.Count, with.Plan.Buckets[0].Cards, with.Cards[3].IsPicked));
        Assert.Equal(with, with.Add(_mix.IdOf("Double 22 1 D22")));
        Assert.Equal(with.Cards[3], (await Deal(with)).Cards[3]);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-012")]
    public async Task OldSettingsAreReadAsAPlan()
    {
        var settings = new RandomSettings();
        settings.DoubleLevelWeights[22] = 1;

        Assert.Equal(Plan((3, "level = D22")), await _saga.Handle(new GetPlanFromSettingsQuery(settings), default));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-014")]
    public async Task ADrawFromBeforeThereWerePlansGetsOneAndAChartAddedByHandIsPicked()
    {
        var mix = new AMixToFilter().With("Good Night S20", "Paradoxx S21", "Murdoch vs Otada S22", "Gargoyle D23");
        mix.Answers(_mediator);
        var settings = new RandomSettings();
        settings.LevelWeights[20] = settings.LevelWeights[21] = settings.LevelWeights[22] = 1;
        var draw = OldDraw(mix, "Good Night S20", "Paradoxx S21", "Murdoch vs Otada S22", "Gargoyle D23");

        var with = await _saga.Handle(new GetDrawWithPlanQuery(draw, settings), default);

        Assert.Equal(Plan((3, "level between S20-S22")), with.Plan);
        Assert.Equal([1, 1, 1, null], with.Cards.Select(card => card.Bucket));
        Assert.Equal(draw.Cards, with.Cards.Select(card => card with { Bucket = null }));
        Assert.True(OpenDraw.From(with).Cards[3].IsPicked);
        Assert.Empty((await Next(OpenDraw.From(with))).Buckets[0].StepsBack);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-014")]
    public async Task TheBucketWithTheFewestChartsTakesItsCardFirstAndNoMoreThanItHasRoomFor()
    {
        var mix = new AMixToFilter().With("Good Night S20", "Paradoxx S20", "Odin S20", "Chimera S21");
        mix.Answers(_mediator);
        var settings = new RandomSettings { Count = 3 };
        settings.LevelWeights[20] = settings.LevelWeights[21] = 1;
        settings.ChartTypeLevelMinimums["S20"] = 1;

        var with = await _saga.Handle(new GetDrawWithPlanQuery(OldDraw(mix, "Chimera S21", "Paradoxx S20", "Odin S20"),
            settings), default);

        Assert.Equal([2, 1, 2], with.Cards.Select(card => card.Bucket));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-014")]
    public async Task WithNothingRememberedThePlanIsThreeFromS15ToS18()
    {
        var with = await _saga.Handle(new GetDrawWithPlanQuery(OldDraw(_mix, "Single 18 1 S18", "Double 20 1 D20"), null), default);

        Assert.Equal(Plan((3, "level between S15-S18")), with.Plan);
        Assert.Equal([1, null], with.Cards.Select(card => card.Bucket));
    }

    [Fact]
    [Trait("Verifies", "RAND-026")]
    public async Task AnotherOrderLaysTheSameCardsAtOnceAndTurnsNoneOver()
    {
        var draw = (await Deal(Plan((6, "level between S18-S23")))).Add(_mix.IdOf("Double 18 1 D18"));
        draw = draw with { Plan = Plan((9, "level between S18-S23")) };

        var easiest = await _saga.Handle(new LayInOrderQuery(draw with { Plan = DrawPlan.From(draw.Plan.Buckets, DrawOrder.EasiestFirst) }), default);
        var shuffled = await _saga.Handle(new LayInOrderQuery(easiest with { Plan = draw.Plan }), default);

        var levels = easiest.Cards.Take(6).Select(card => LevelOf(card)[1..]).ToArray();
        Assert.Equal(levels.Order(), levels);
        Assert.True(easiest.Cards[6].IsPicked);
        Assert.Equal(draw.Cards.Select(card => card.Id).Order(), easiest.Cards.Select(card => card.Id).Order());
        Assert.Equal(draw.Cards.Select(card => card.Id).Order(), shuffled.Cards.Select(card => card.Id).Order());
        Assert.NotEqual(easiest.Cards, shuffled.Cards);
    }

    private void SignIn(Guid? id = null)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(id ?? Guid.NewGuid()).Build());
    }

    private Task<OpenDraw> Deal(DrawPlan plan)
    {
        return Deal(new OpenDraw(MixEnum.Phoenix2, plan, []));
    }

    private Task<OpenDraw> Deal(OpenDraw draw)
    {
        return _saga.Handle(new DealDrawQuery(draw), CancellationToken.None);
    }

    private Task<NextDeal> Next(OpenDraw draw)
    {
        return _saga.Handle(new GetNextDealQuery(draw), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    public async Task AMatchWithoutBucketsGetsOneForEveryThirtyOfItsCardsFromTheLevelsTheyAreOn()
    {
        var names = Enumerable.Range(1, 6).SelectMany(i => new[] { 19, 20, 21, 22, 23 }.Select(level => $"Single {level} {i} S{level}"))
            .Concat(Enumerable.Range(1, 6).SelectMany(i => new[] { $"Double 18 {i} D18", $"Double 20 {i} D20" })).Append("Double 21 1 D21").ToArray();
        var match = OldDraw(_mix, names);
        match = match with { Cards = [..match.Cards, new DrawCardDto(Guid.NewGuid(), Guid.NewGuid(), 44, DrawCardState.None)] };

        var opened = await _saga.Handle(new GetPlanOfAMatchQuery(match), default);

        Assert.Equal([(30, "level >= S19"), (13, "level in (D18, D20-D21)")], opened.Plan!.Buckets.Select(bucket => (bucket.Cards, bucket.Filter)));
        Assert.Equal([..Enumerable.Repeat<int?>(1, 30), ..Enumerable.Repeat<int?>(2, 13), null], opened.Cards.Select(card => card.Bucket));
        Assert.Equal(match.Cards.Select(card => (card.PullId, card.State)), opened.Cards.Select(card => (card.PullId, card.State)));
        var next = await Next(OpenDraw.From(opened));
        Assert.True(next.IsTheWholeDraw);
        Assert.All(next.Buckets, bucket => Assert.Equal((0, 0), (bucket.StepsBack.Count, bucket.Missing)));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    public async Task AMatchWithoutACardOpensToo()
    {
        var opened = await _saga.Handle(new GetPlanOfAMatchQuery(OldDraw(_mix)), default);

        Assert.Single((await Deal(opened.Plan!)).Cards);
    }

    private string LevelOf(OpenCard card)
    {
        return _mix.NameOf(card.ChartId).Split(' ')[^1];
    }

    private static DrawPlan Plan(params (int Cards, string Filter)[] buckets)
    {
        return DrawPlan.From(buckets.Select((bucket, i) => DrawBucket.From(i + 1, bucket.Cards, bucket.Filter)));
    }

    private static Dictionary<FilterLevel, int> Odds(int s20, int s21)
    {
        return new Dictionary<FilterLevel, int>
        {
            [new FilterLevel(ChartTypeCategory.Single, 20)] = s20, [new FilterLevel(ChartTypeCategory.Single, 21)] = s21
        };
    }

    private static DrawDto OldDraw(AMixToFilter mix, params string[] charts)
    {
        return new DrawDto(Guid.NewGuid(), Guid.NewGuid(), MixEnum.Phoenix2, null, charts.Select((name, i) =>
            new DrawCardDto(Guid.NewGuid(), mix.IdOf(name), i + 1, i == 1 ? DrawCardState.Vetoed : DrawCardState.None)).ToArray());
    }
}
