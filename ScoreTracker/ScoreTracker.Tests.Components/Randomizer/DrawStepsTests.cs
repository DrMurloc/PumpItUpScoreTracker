using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class DrawStepsTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    private readonly DrawSteps _steps = new();

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void PlusPressedThreeTimesIsOneStepAndTheFourthAfterAWhileAnother()
    {
        _steps.Remember(With(3), Noon, "number 1");
        _steps.Remember(With(4), Noon.AddSeconds(1), "number 1");
        _steps.Remember(With(5), Noon.AddSeconds(2), "number 1");
        _steps.Remember(With(6), Noon.AddSeconds(5), "number 1");

        Assert.Equal(6, CardsOf(_steps.GoBack(With(7))));
        Assert.Equal(3, CardsOf(_steps.GoBack(With(6))));
        Assert.Null(_steps.GoBack(With(3)));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void TheWritingOfOneConditionIsOneStepHoweverLongItTakes()
    {
        _steps.Remember(With(1), Noon, $"{DrawSteps.Writing} 1 1");
        _steps.Remember(With(2), Noon.AddMinutes(3), $"{DrawSteps.Writing} 1 1");
        _steps.Remember(With(3), Noon.AddMinutes(4), $"{DrawSteps.Writing} 1 2");

        Assert.Equal(3, CardsOf(_steps.GoBack(With(4))));
        Assert.Equal(1, CardsOf(_steps.GoBack(With(3))));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void SixtyStepsAreKept()
    {
        for (var i = 1; i <= 70; i++) _steps.Remember(Dealt(i), Noon);

        var many = 0;
        while (_steps.GoBack(Dealt(71 - many)) != null) many++;

        Assert.Equal(DrawSteps.MostSteps, many);
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void TheStepBeforeADrawIsTheDrawAsItLay()
    {
        _steps.Remember(With(3), Noon);
        _steps.Remember(With(4, isSettled: false), Noon);
        _steps.RememberTheDraw(With(5, isSettled: false));

        Assert.Equal(3, CardsOf(_steps.GoBack(With(6))));
        Assert.False(_steps.CanGoBack(With(3)));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void WhatWasTakenBackCanBeDoneAgainUntilSomethingElseIs()
    {
        _steps.Remember(With(3), Noon);
        var back = _steps.GoBack(With(4))!;
        Assert.Equal(4, CardsOf(_steps.GoForward(back)));

        _steps.GoBack(With(4));
        _steps.Remember(With(3), Noon);
        Assert.Null(_steps.GoForward(With(5)));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public void FourDrawsFromEarlierAreOfferedEachAsItLayLast()
    {
        for (var deal = 1; deal <= 7; deal++) _steps.Note(Dealt(deal));
        _steps.Note(Dealt(5) with { OnBoard = 9 });

        var earlier = _steps.Earlier(Dealt(7));

        Assert.Equal([6, 5, 4, 3], earlier.Select(draw => draw.Deal));
        Assert.Equal(9, earlier[1].OnBoard);
        Assert.Equal([7, 6, 4, 3], _steps.Earlier(Dealt(5)).Select(draw => draw.Deal));
    }

    private static int? CardsOf(LyingDraw? step) => step?.Draw.Plan.Buckets[0].Cards;

    private static LyingDraw Dealt(int deal) => With(deal % 30 + 1) with { Deal = deal };

    private static LyingDraw With(int cards, bool isSettled = true) => new(new OpenDraw(MixEnum.Phoenix2, DrawPlan.From([DrawBucket.From(1, cards, "level = S20")]), []),
        new NextDeal([new NextOfBucket(1, 6, cards, 0)], isSettled, []), 1, 0);
}
