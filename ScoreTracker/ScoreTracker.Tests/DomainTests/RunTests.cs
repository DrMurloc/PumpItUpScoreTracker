using System;
using System.Linq;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RunTests
{
    private static readonly DateTimeOffset Nine = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private static RunErrorRecord Error(bool wentOn, int number = 0) => new(Nine, "Step", TimeSpan.Zero, "Kind", $"{number}", "Where", wentOn);

    private static RunRecord Finished(DateTimeOffset beganAt, int minutes, params RunErrorRecord[] errors)
    {
        var run = new Run("check-discord-gateway", RunKind.Job, beganAt, true);
        foreach (var error in errors) run.Keep(error);
        run.EndStep(beganAt.AddMinutes(minutes));
        return run.ToRecord();
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public void TwentyErrorsOfEachKindAreKeptAndTheRestAreCounted()
    {
        var run = new Run("rebuild-leaderboards", RunKind.Job, Nine);
        foreach (var i in Enumerable.Range(0, 23)) run.Keep(Error(false, i));
        foreach (var i in Enumerable.Range(0, 25)) run.Keep(Error(true, i));

        var record = run.ToRecord();

        Assert.Equal((20, 20), (record.Errors.Count(e => !e.WentOn), record.Errors.Count(e => e.WentOn)));
        Assert.Equal((3, 5), (record.MoreCrashes, record.MoreWentOn));
        Assert.Equal("19", record.Errors.Last(e => !e.WentOn).Message);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public void AnErrorIsCutAtEightThousandCharactersInAll()
    {
        var step = new Step(new Run("count-scores", RunKind.Job, Nine), "Step", Nine, Mock.Of<IDateTimeOffsetAccessor>());

        var error = step.End(new InvalidOperationException(new string('m', 7000), new Exception(new string('i', 7000))), Nine)!;

        Assert.Equal(7000, error.Message.Length);
        Assert.StartsWith("---> System.Exception: iii", error.Where);
        Assert.Equal(8000, error.Kind.Length + error.Message.Length + error.Where.Length);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-005")]
    public void ADaysLineSaysHowManyThereWereWhenTheLastOneEndedAndHowLongTheLongestTook()
    {
        var day = Run.AddToItsDay(Finished(Nine, 3, Error(true)), Finished(Nine.AddHours(1), 1, Error(true)));

        Assert.Equal((2, Nine, Nine.AddMinutes(61), TimeSpan.FromMinutes(3)), (day.Times, day.BeganAt, day.EndedAt, day.Longest));
        Assert.Equal((2, 0), (day.Errors.Count, day.MoreWentOn));
    }

    [Theory]
    [Trait("Verifies", "RUNLOG-005")]
    [InlineData("*/5 * * * *", true)]
    [InlineData("0,30 * * * *", true)]
    [InlineData("50 * * * *", false)]
    [InlineData("10 */6 * * *", false)]
    [InlineData("30 16 * * 0", false)]
    [InlineData("", false)]
    public void MoreThanOnceAnHourIsAllTheTime(string cron, bool expected)
    {
        Assert.Equal(expected, Run.IsScheduledAllTheTime(cron));
    }
}
