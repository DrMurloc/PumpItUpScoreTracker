using System;
using ScoreTracker.Domain.Services;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayWeekTests
{
    [Theory]
    [InlineData("2026-12-21", "2026-12-21")]
    [InlineData("2026-12-22", "2026-12-21")]
    [InlineData("2026-12-27", "2026-12-21")]
    [InlineData("2027-01-03", "2026-12-28")]
    [Trait("Verifies", "NUMBERS-009")]
    public void AWeekStartsOnItsMonday(string day, string monday)
    {
        Assert.Equal(DateOnly.Parse(monday), PlayWeek.Of(DateOnly.Parse(day)));
    }

    [Theory]
    [InlineData("2024-06-24T08:35:22Z", "2024-06-17")]
    [InlineData("2024-07-15T10:22:14Z", "2024-07-08")]
    [InlineData("2024-07-22T04:00:00Z", "2024-07-15")]
    [InlineData("2026-04-20T04:00:00Z", "2026-04-13")]
    [InlineData("2026-04-27T09:00:02Z", "2026-04-20")]
    [InlineData("2026-12-21T05:00:13Z", "2026-12-14")]
    [InlineData("2026-12-22T05:00:04Z", "2026-12-14")]
    [InlineData("2026-12-28T05:00:00Z", "2026-12-21")]
    [Trait("Verifies", "BOARDS-016")]
    public void ABoardsWeekIsTheOneBeforeItTurnedWhateverTheHour(string ended, string monday)
    {
        Assert.Equal(DateOnly.Parse(monday), PlayWeek.OfTheBoardThatEnds(DateTimeOffset.Parse(ended)));
    }
}
