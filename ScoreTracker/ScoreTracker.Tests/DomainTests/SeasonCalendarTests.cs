using System;
using ScoreTracker.Seasons.Domain;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SeasonCalendarTests
{
    private static readonly SeasonId Summer2026 = SeasonId.From(2026, 3);
    private static readonly SeasonId Fall2026 = SeasonId.From(2026, 4);

    [Fact]
    [Trait("Verifies", "SEASON-001")]
    public void AQuarterTurnsOverAtMidnightUtcMinusFiveLikeMarchOfMurlocs()
    {
        // 04:59:59Z on 1 October is still 23:59:59 on 30 September in the boundary offset.
        Assert.Equal(Summer2026, SeasonCalendar.QuarterAt(new DateTimeOffset(2026, 10, 1, 4, 59, 59, TimeSpan.Zero)));
        Assert.Equal(Fall2026, SeasonCalendar.QuarterAt(new DateTimeOffset(2026, 10, 1, 5, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    [Trait("Verifies", "SEASON-001")]
    public void AWindowRunsFromTheFirstMidnightToTheLastSecondOfTheQuarter()
    {
        Assert.Equal(new DateTimeOffset(2026, 10, 1, 0, 0, 0, SeasonCalendar.Offset), SeasonCalendar.StartOf(Fall2026));
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 23, 59, 59, SeasonCalendar.Offset), SeasonCalendar.EndOf(Fall2026));
        Assert.Equal(new DateTimeOffset(2026, 9, 30, 23, 59, 59, SeasonCalendar.Offset), SeasonCalendar.EndOf(Summer2026));
    }

    [Fact]
    public void TheNextQuarterWrapsTheYear()
    {
        Assert.Equal(Fall2026, SeasonCalendar.Next(Summer2026));
        Assert.Equal(SeasonId.From(2027, 1), SeasonCalendar.Next(Fall2026));
    }

    [Fact]
    [Trait("Verifies", "SEASON-001")]
    public void SeasonsAreNamedTheWayMarchOfMurlocsNamesThem()
    {
        Assert.Equal("Summer 2026", SeasonCalendar.NameOf(Summer2026));
        Assert.Equal("Fall 2026", SeasonCalendar.NameOf(Fall2026));
        Assert.Equal("Winter 2027", SeasonCalendar.NameOf(SeasonId.From(2027, 1)));
        Assert.Equal("Spring 2027", SeasonCalendar.NameOf(SeasonId.From(2027, 2)));
    }

    [Fact]
    [Trait("Verifies", "SEASON-004")]
    public void ASeasonHasEndedTheSecondAfterItsBoundaryAndNotAtIt()
    {
        // No grace (D13): the last second of the quarter is still inside it, and the next second is
        // not. The season is closed from there on, and the next roll is what stamps the seal.
        var boundary = SeasonCalendar.EndOf(Summer2026);

        Assert.False(SeasonCalendar.HasEnded(Summer2026, boundary));
        Assert.True(SeasonCalendar.HasEnded(Summer2026, boundary.AddSeconds(1)));
        Assert.False(SeasonCalendar.HasEnded(Fall2026, boundary.AddSeconds(1)));
    }

    [Fact]
    [Trait("Verifies", "SEASON-001")]
    public void TheFirstSeasonIsSummer2026()
    {
        Assert.Equal(Summer2026, SeasonCalendar.First);
    }
}
