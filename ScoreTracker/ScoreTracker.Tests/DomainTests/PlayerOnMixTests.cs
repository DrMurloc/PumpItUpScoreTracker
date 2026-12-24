using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayerOnMixTests
{
    private static readonly Chart Chart = new ChartBuilder().Build();

    private static PlayerOnMix Playing(params (string At, bool HasADate)[] plays)
    {
        return new PlayerOnMix(MixEnum.Phoenix2, plays.Select(p => new RecapPlay(Chart, DateTimeOffset.Parse(p.At),
                p.HasADate, 950_000, null, false, false, false, false, null)),
            new Dictionary<Guid, PassedChart>());
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    public void ASessionLastsUntilMoreThanEightHoursPassWithoutAPlay()
    {
        var player = Playing(("2026-10-04T15:00:00Z", true), ("2026-10-03T19:00:00Z", true),
            ("2026-10-03T23:30:00Z", true), ("2026-10-04T06:45:00Z", true));

        Assert.Equal(new[] { 3, 1 }, player.Sessions.Select(s => s.Count));
        Assert.Equal(DateTimeOffset.Parse("2026-10-04T15:00:00Z"), Assert.Single(player.Sessions[1]).At);
    }

    [Theory]
    [Trait("Verifies", "DECK-003")]
    [InlineData("2026-10-04T03:00:00Z", 1)]
    [InlineData("2026-10-04T03:00:01Z", 2)]
    public void ExactlyEightHoursIsStillTheSameSession(string next, int sessions)
    {
        Assert.Equal(sessions, Playing(("2026-10-03T19:00:00Z", true), (next, true)).Sessions.Count);
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    public void APlayWithoutADateBelongsToNoSession()
    {
        var player = Playing(("2026-10-03T19:00:00Z", true), ("2026-10-03T19:04:00Z", false),
            ("2026-10-08T12:00:00Z", false));

        Assert.Equal(3, player.Plays.Count);
        Assert.Single(Assert.Single(player.Sessions));
    }
}
