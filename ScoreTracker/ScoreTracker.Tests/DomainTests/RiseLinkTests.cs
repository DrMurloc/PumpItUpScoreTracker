using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RiseLinkTests
{
    private static readonly Chart Single = Skybound(ChartType.Single, 18);
    private static readonly Chart Double = Skybound(ChartType.Double, 20);
    private static readonly Chart CoOp = Skybound(ChartType.CoOp, 2);

    private static readonly Chart OrdinaryDouble = new ChartBuilder().WithMix(MixEnum.Phoenix2)
        .WithChannel(Channel.Original).WithType(ChartType.Double).WithLevel(20);

    [Theory]
    [InlineData(ChartType.Single, false)]
    [InlineData(ChartType.CoOp, false)]
    [InlineData(ChartType.Double, true)]
    [Trait("Verifies", "CHANNEL-015")]
    public void OnlyADoubleProvesTheLinkBecauseAFriendCanOpenTheOthers(ChartType played, bool linked)
    {
        var chart = new[] { Single, Double, CoOp }.Single(c => c.Type == played);

        Assert.Equal(linked, IsLinked(null, Pass(chart), Pass(OrdinaryDouble)));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-015")]
    public void ABrokenRunOnADoubleProvesItToo()
    {
        Assert.True(IsLinked(null, Pass(Double) with { IsBroken = true }));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-015")]
    public void NoScoreOrAScoreOnAChartTheMixDoesNotHoldProvesNothing()
    {
        Assert.False(IsLinked(null));
        Assert.False(IsLinked(null, Pass(new ChartBuilder().WithType(ChartType.Double))));
    }

    [Theory]
    [InlineData("True", true)]
    [InlineData("true", true)]
    [InlineData("False", false)]
    [InlineData("false", false)]
    [Trait("Verifies", "CHANNEL-015")]
    [Trait("Verifies", "ACCOUNT-018")]
    public void OnceTouchedTheSwitchWinsOverTheScores(string saved, bool linked)
    {
        Assert.Equal(linked, IsLinked(saved, Pass(Double)));
        Assert.Equal(linked, IsLinked(saved));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-015")]
    public void WithoutTheLinkOnlyAChartThatNeedsItAndHasNoScoreIsLeftOut()
    {
        Assert.True(RiseLink.LeavesOut(Single, hasScore: false));
        Assert.True(RiseLink.LeavesOut(Double, hasScore: false));
        Assert.True(RiseLink.LeavesOut(CoOp, hasScore: false));
        Assert.False(RiseLink.LeavesOut(Single, hasScore: true));
        Assert.False(RiseLink.LeavesOut(OrdinaryDouble, hasScore: false));
    }

    private static bool IsLinked(string? saved, params RecordedPhoenixScore[] scores)
    {
        return RiseLink.IsLinked(RiseLink.Choice(saved), scores,
            new[] { Single, Double, CoOp, OrdinaryDouble }.ToDictionary(c => c.Id));
    }

    private static Chart Skybound(ChartType type, int level)
    {
        return new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName("Skybound").WithChannel(Channel.RiseVol1)
            .WithType(type).WithLevel(level);
    }

    private static RecordedPhoenixScore Pass(Chart chart)
    {
        return new RecordedPhoenixScore(chart.Id, 961_000, PhoenixPlate.SuperbGame, false,
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
    }
}
