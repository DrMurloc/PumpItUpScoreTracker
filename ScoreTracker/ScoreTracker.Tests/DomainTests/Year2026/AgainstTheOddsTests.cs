using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class AgainstTheOddsTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;

    private readonly Chart _s21 = new ChartBuilder().WithSongName("Acquire").WithLevel(21).WithNoteCount(1000).Build();
    private readonly Chart _d26 = new ChartBuilder().WithSongName("Conflict").WithType(ChartType.Double).WithLevel(26)
        .WithNoteCount(1000).Build();

    private static RecapPlayBuilder ARun(Chart chart, int misses, int bads = 5, int score = 930_000)
    {
        return new RecapPlayBuilder().On(chart).Scoring(score)
            .Judged(chart.NoteCount!.Value - misses - bads, 0, 0, bads, misses);
    }

    private static RecapPlayBuilder Cut(Chart chart, int judged, int bads = 10, int misses = 30)
    {
        return new RecapPlayBuilder().On(chart).Judged(judged - bads - misses, 0, 0, bads, misses).CutShort();
    }

    private static RecapPlayer Doing(params RecapPlayBuilder[] plays)
    {
        return new RecapPlayerBuilder().Played(plays.InSessionsOf(1000));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(990, 10)]
    [InlineData(989, null)]
    [InlineData(999, 1)]
    [InlineData(1000, null)]
    public void TenNotesFromHomeIsALifebarThatRanOutWithTenNotesOrFewerToGo(int judged, int? notesLeft)
    {
        Assert.Equal(notesLeft, Achievement2026.TenNotesFromHome.DoneBy(Doing(Cut(_s21, judged)))?.Number);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(4, 4, true)]
    [InlineData(4, 3, false)]
    public void TheRunHasEightMissesAndBadsTogether(int bads, int misses, bool isHeld)
    {
        Assert.Equal(isHeld, Achievement2026.TenNotesFromHome.DoneBy(Doing(Cut(_s21, 995, bads, misses))) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void AStopAWalkOffAFinishedRunAndACoOpAreNotTenNotesFromHome()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).WithNoteCount(1000).Build();

        Assert.Null(Achievement2026.TenNotesFromHome.DoneBy(Doing(Cut(_s21, 995).Stopped(), Cut(_s21, 995).WalkedOff(),
            Cut(coOp, 995), ARun(_s21, 40).Failed())));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void TheFewestNotesLeftAreToldAndThenTheEarlierRun()
    {
        var done = Achievement2026.TenNotesFromHome.DoneBy(Doing(Cut(_s21, 995), Cut(_s21, 997), Cut(_d26, 997)))!;

        Assert.Equal(new Achieved(_s21.Id, 3, null, null), done.InNumbers());
    }

    private RecapPlayer Others(int passes, int fails)
    {
        return Doing(Enumerable.Range(0, passes + fails).Select(i =>
        {
            var run = ARun(_s21, 30, score: 900_000 + i);
            return i < passes ? run : run.Failed();
        }).ToArray());
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void HowIsThatAPassIsAPassWhenTenOrFewerOfTheHundredMostSimilarRunsWere(int passes, bool isHeld)
    {
        var farAway = Doing(AMadeUpYear.Charts(60, 12).Select(chart => ARun(chart, 0)).ToArray());

        var done = Achievement2026.HowIsThatAPass.DoneBy(Doing(ARun(_s21, 31)), Others(passes, 100 - passes), farAway);

        Assert.Equal(isHeld ? new Achieved(_s21.Id, 31, null, null) : null, done?.InNumbers());
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void ItTakesFiveMissesALevelOfTenAndAHundredRunsToCompareWith(int misses, bool isHeld)
    {
        var s9 = new ChartBuilder().WithLevel(9).WithNoteCount(1000).Build();
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).WithNoteCount(1000).Build();

        Assert.Equal(isHeld, Achievement2026.HowIsThatAPass.DoneBy(Doing(ARun(_s21, misses)), Others(0, 100)) != null);
        Assert.Null(Achievement2026.HowIsThatAPass.DoneBy(Doing(ARun(s9, 9), ARun(coOp, 9)), Others(0, 100)));
        Assert.Null(Achievement2026.HowIsThatAPass.DoneBy(Doing(ARun(_s21, 31)), Others(0, 99)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(999, true)]
    [InlineData(1000, false)]
    public void TheThousandPassesWithTheMostMissesAreLookedAtAndNoMore(int withMore, bool isHeld)
    {
        var easy = new ChartBuilder().WithLevel(12).WithNoteCount(1000).Build();
        var others = Enumerable.Range(0, 100).Select(i => ARun(_s21, 5, score: 900_000 + i).Failed())
            .Concat(Enumerable.Range(0, 100).Select(i => ARun(easy, 40, score: 900_000 + i)));
        var own = Enumerable.Range(0, withMore).Select(i => ARun(easy, 40, score: 800_000 + i)).Prepend(ARun(_s21, 5));

        Assert.Equal(isHeld, Achievement2026.HowIsThatAPass.DoneBy(Doing(own.ToArray()), Doing(others.ToArray())) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void TheUnlikeliestPassIsToldAndThenTheHigherLevel()
    {
        var likely = new ChartBuilder().WithLevel(15).WithNoteCount(1000).Build();
        var others = Doing(Enumerable.Range(0, 100).Select(i => ARun(_s21, 30, score: 900_000 + i).Failed())
            .Concat(Enumerable.Range(0, 100).Select(i => i < 9
                ? ARun(likely, 30, score: 900_000 + i)
                : ARun(likely, 30, score: 900_000 + i).Failed())).ToArray());

        Assert.Equal(_s21.Id,
            Achievement2026.HowIsThatAPass.DoneBy(Doing(ARun(likely, 30), ARun(_s21, 30)), others)!.Chart!.Id);
        Assert.Equal(_s21.Id, Achievement2026.HowIsThatAPass.DoneBy(
            Doing(ARun(likely with { Level = 20 }, 30), ARun(_s21, 30)), Others(0, 100))!.Chart!.Id);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-006")]
    public void YourOwnRunsAreNotOthersNorAreThoseOfYourSecondAccount()
    {
        var own = Enumerable.Range(0, 40).Select(i => ARun(_s21, 31, score: 800_000 + i).Failed())
            .Append(ARun(_s21, 31)).ToArray();
        var player = Doing(own);
        var second = new RecapPlayerBuilder().AsSecondAccountOf(player.Id).Played(own.InSessionsOf(1000)).Build();

        Assert.Null(Achievement2026.HowIsThatAPass.DoneBy(player, second, Others(11, 89)));
        Assert.Null(Achievement2026.HowIsThatAPass.DoneBy(second, player, Others(11, 89)));
        Assert.NotNull(Achievement2026.HowIsThatAPass.DoneBy(player, second, Others(10, 90)));
        Assert.NotNull(Achievement2026.HowIsThatAPass.DoneBy(second, player, Others(10, 90)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-006")]
    [InlineData(1000, 99, 116, 97, 97, 1)]
    [InlineData(1000, 99, 114, 97, 97, 0)]
    [InlineData(1000, 99, 99, 97, 140, 1)]
    [InlineData(1000, 99, 99, 97, 138, 0)]
    [InlineData(1170, 99, 116, 97, 114, 1)]
    [InlineData(1150, 99, 114, 97, 112, 0)]
    public void OneLevelWeighsAsMuchAsSixteenPercentOfNotesOrMissesAndFortyTwoOfBads(int notes, int misses,
        int otherMisses, int bads, int otherBads, int isTheLevelNearer)
    {
        var aLevelHigher = _d26 with { Level = 22 };
        var differently = _s21 with { Id = Guid.NewGuid(), NoteCount = notes };
        var runs = new SimilarRuns(new[]
        {
            (Guid.NewGuid(), FinishedRun.Of(ARun(aLevelHigher, misses, bads))),
            (Guid.NewGuid(), FinishedRun.Of(ARun(differently, otherMisses, otherBads).Failed()))
        });

        Assert.Equal(isTheLevelNearer, runs.PassesAmongTheNearest(1, FinishedRun.Of(ARun(_s21, misses, bads)), Guid.NewGuid()));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-006")]
    public void TheNearestAreTheNearestAmongThousands()
    {
        var chance = new Random(11);
        var people = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
        var charts = Enumerable.Range(0, 300).Select(_ => new ChartBuilder().WithLevel(chance.Next(10, 28))
            .WithNoteCount(chance.Next(300, 2500)).Build()).ToArray();
        RecapPlay Any()
        {
            var run = ARun(charts[chance.Next(charts.Length)], chance.Next(60), chance.Next(40));
            return chance.Next(3) == 0 ? run.Failed() : run;
        }
        double Apart(RecapPlay one, RecapPlay other)
        {
            double[] Of(RecapPlay run) => new[]
            {
                (int)run.Chart.Level, Math.Log(run.Chart.NoteCount!.Value) / .15,
                Math.Log((run.Judgements!.Misses + 1.0) / run.Chart.NoteCount.Value) / .15,
                Math.Log((run.Judgements.Bads + 3.0) / run.Chart.NoteCount.Value) / .35
            };
            return Of(one).Zip(Of(other), (a, b) => (a - b) * (a - b)).Sum();
        }

        var runs = Enumerable.Range(0, 4000).Select(i => (Person: people[i < 1500 ? 0 : chance.Next(6)], Run: Any())).ToArray();
        var similar = new SimilarRuns(runs.Select(run => (run.Person, FinishedRun.Of(run.Run))));

        for (var i = 0; i < 40; i++)
        {
            var (person, run) = runs[i * 97];
            Assert.Equal(runs.Where(other => other.Person != person).OrderBy(other => Apart(run, other.Run)).Take(100)
                .Count(other => !other.Run.IsBroken), similar.PassesAmongTheNearest(100, FinishedRun.Of(run), person));
        }
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-006")]
    public void OnlyFinishedRunsWithAJudgmentForEveryNoteAreComparedWithEachOnce()
    {
        var player = Doing(ARun(_s21, 31), ARun(_s21, 31), ARun(_d26, 40).Failed(), Cut(_s21, 900), Cut(_s21, 1000),
            ARun(_s21, 31).Judged(100, 0, 0, 5, 31), new RecapPlayBuilder().On(_s21),
            ARun(new ChartBuilder().WithLevel(9).WithNoteCount(1000).Build(), 31));

        Assert.Equal(new[] { _s21.Id, _d26.Id },
            JudgedRuns.FinishedOf(player.Scores.Mixes[MixEnum.Phoenix2]).Select(run => run.Chart.Id));
    }

    private static RecapPlayer[] FirstTriesOfOthers(int people, int passed, Chart chart)
    {
        return Enumerable.Range(0, people).Select(i => i < passed
            ? Doing(ARun(chart, 5))
            : i % 3 == 0
                ? Doing(Cut(chart, 500).WalkedOff(), ARun(chart, 5))
                : i % 3 == 1
                    ? Doing(Cut(chart, 500).Stopped(), ARun(chart, 5))
                    : Doing(ARun(chart, 50).Failed(), ARun(chart, 5))).ToArray();
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(10, 3, true)]
    [InlineData(10, 4, false)]
    [InlineData(12, 4, true)]
    [InlineData(9, 0, false)]
    public void WhatsEveryoneComplainingAboutIsAFirstTryAThirdOrFewerOfTenOthersPassed(int others, int passed,
        bool isHeld)
    {
        var done = Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(Doing(ARun(_d26, 9)),
            FirstTriesOfOthers(others, passed, _d26));

        Assert.Equal(isHeld ? new Achieved(_d26.Id, passed, others, null) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void OnlyAFirstTryWithJudgmentsOnASingleOrDoubleCountsYoursAndTheirs()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).WithNoteCount(1000).Build();
        var others = FirstTriesOfOthers(10, 0, _d26);
        var typed = Doing(new RecapPlayBuilder().On(_d26).WithoutADate(), ARun(_d26, 5));

        Assert.Null(Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(Doing(ARun(coOp, 9)),
            FirstTriesOfOthers(10, 0, coOp)));
        Assert.Null(Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(Doing(ARun(_d26, 60).Failed(), ARun(_d26, 9)), others));
        Assert.Null(Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(typed, others));
        Assert.Null(Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(Doing(ARun(_d26, 9)),
            others.Skip(1).Append(typed).ToArray()));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void TheSmallestShareOfTheOthersIsToldAndThenTheHigherLevel()
    {
        var charts = new[] { _d26 with { Id = Guid.NewGuid() }, _s21, _d26, _d26 with { Id = Guid.NewGuid() } };
        var others = FirstTriesOfOthers(12, 3, charts[0]).Concat(FirstTriesOfOthers(12, 2, charts[1]))
            .Concat(FirstTriesOfOthers(18, 3, charts[2])).Concat(FirstTriesOfOthers(12, 2, charts[3])).ToArray();

        var done = Achievement2026.WhatsEveryoneComplainingAbout.DoneBy(
            Doing(charts.Select(chart => ARun(chart, 9)).ToArray()), others)!;

        Assert.Equal(new Achieved(_d26.Id, 3, 18, null), done.InNumbers());
    }

    private static RecapPlayer Failing(Chart chart, int daysLater = 0, params RecapPlayBuilder[] then)
    {
        return new RecapPlayerBuilder().Played(then.Prepend(ARun(chart, 90).Failed()).Prepend(ARun(chart, 90).Failed())
            .InSessionsOf(100, Evening.AddDays(daysLater)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-005")]
    [InlineData(3, true)]
    [InlineData(2, false)]
    public void FirstThroughTheWallIsTheFirstPassHereOfAChartThreeOthersHadFailed(int others, bool isHeld)
    {
        var failed = Enumerable.Range(0, others).Select(_ => Failing(_d26)).Append(Failing(_d26, 20)).ToArray();
        var player = new RecapPlayerBuilder().Played(new[] { ARun(_d26, 9) }.InSessionsOf(1, Evening.AddDays(7)))
            .Played(new[] { ARun(_d26, 8) }.InSessionsOf(1, Evening.AddDays(30)));

        var done = Achievement2026.FirstThroughTheWall.DoneBy(player, failed);

        Assert.Equal(isHeld ? new Achieved(_d26.Id, others, null, null) : null, done?.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void AWallWithNoWitnessIsNobodys()
    {
        var failed = Enumerable.Range(0, 5).Select(_ => Failing(_d26)).ToArray();
        var typed = Failing(_d26, 1, new RecapPlayBuilder().On(_d26).WithoutADate());
        var later = Failing(_d26, 8, ARun(_d26, 9));

        Assert.NotNull(Achievement2026.FirstThroughTheWall.DoneBy(later, failed));
        Assert.Null(Achievement2026.FirstThroughTheWall.DoneBy(later, failed.Append(typed).ToArray()));
        Assert.Null(Achievement2026.FirstThroughTheWall.DoneBy(typed, failed.Append(later).ToArray()));
        Assert.Null(Achievement2026.FirstThroughTheWall.DoneBy(Failing(_d26, 8, new RecapPlayBuilder().On(_d26)), failed));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    [Trait("Verifies", "DECK-010")]
    public void StopsAreNoFailsAtAWallAndNeitherAreYourOwn()
    {
        var stopping = Doing(ARun(_d26, 90).Stopped());
        var first = Failing(_d26, 1, ARun(_d26, 9));
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id)
            .Played(new[] { ARun(_d26, 90).Failed(), ARun(_d26, 9) }.InSessionsOf(9, Evening.AddDays(1))).Build();
        var two = new[] { Failing(_d26), Failing(_d26), stopping };

        Assert.Null(Achievement2026.FirstThroughTheWall.DoneBy(first, two.Append(second).ToArray()));
        Assert.Null(Achievement2026.FirstThroughTheWall.DoneBy(second, two.Append(first).ToArray()));
        Assert.Equal(3, Achievement2026.FirstThroughTheWall.DoneBy(first, two.Append(Failing(_d26)).ToArray())!.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void TwoWhoPassAWallInTheSameSecondBothGetThroughFirst()
    {
        RecapPlayer Passing()
        {
            return new RecapPlayerBuilder().Played(new[] { ARun(_d26, 9) }.InSessionsOf(1, Evening.AddDays(7)));
        }

        var failed = Enumerable.Range(0, 3).Select(_ => Failing(_d26)).ToArray();
        var (one, other) = (Passing(), Passing());

        Assert.NotNull(Achievement2026.FirstThroughTheWall.DoneBy(one, failed.Append(other).ToArray()));
        Assert.NotNull(Achievement2026.FirstThroughTheWall.DoneBy(other, failed.Append(one).ToArray()));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-005")]
    public void TheMostWhoHadFailedAreToldAndThenTheEarlierPassWhateverTheLevel()
    {
        var charts = new[] { _s21, _d26, _s21 with { Id = Guid.NewGuid() } };
        var others = Enumerable.Range(0, 4).Select(_ => Failing(charts[0])).Concat(Enumerable.Range(0, 4)
            .Select(_ => Failing(charts[1]))).Concat(Enumerable.Range(0, 3).Select(_ => Failing(charts[2]))).ToArray();
        var player = new RecapPlayerBuilder().Played(new[] { ARun(charts[2], 9), ARun(charts[0], 9), ARun(charts[1], 9) }
            .InSessionsOf(9, Evening.AddDays(7)));

        var done = Achievement2026.FirstThroughTheWall.DoneBy(player, others)!;

        Assert.Equal(new Achieved(charts[0].Id, 4, null, null), done.InNumbers());
    }
}
